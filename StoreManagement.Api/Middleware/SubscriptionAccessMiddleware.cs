using System.Security.Claims;
using System.Text.Json;
using SubscriptionPlatform.Core;
using Dapper;
using MySqlConnector;

namespace StoreManagement.Api.Middleware;

public sealed class SubscriptionAccessMiddleware(RequestDelegate next, ILogger<SubscriptionAccessMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, StoreSubscriptionService subscriptions)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api") || path.StartsWithSegments("/api/auth") ||
            path.StartsWithSegments("/api/subscription") || path.StartsWithSegments("/api/store/profile") ||
            path.StartsWithSegments("/health") || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? context.User.FindFirst("userId")?.Value;
        if (!int.TryParse(userId, out var id)) { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return; }

        // AdminAccountAccess is maintained by the platform admin API. A disabled
        // or soft-deleted account must stop at this boundary before any tenant
        // operation is allowed to proceed.
        try
        {
            await using var accessConnection = new MySqlConnection(
                context.RequestServices.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection"));
            var accessState = await accessConnection.QuerySingleOrDefaultAsync<(int IsDisabled, int IsDeleted)?>(
                "SELECT CAST(COALESCE(IsDisabled, 0) AS SIGNED) AS IsDisabled, CAST(COALESCE(IsDeleted, 0) AS SIGNED) AS IsDeleted FROM AdminAccountAccess WHERE UserId = @UserId LIMIT 1",
                new { UserId = id });
            if (accessState is not null && (accessState.Value.IsDisabled == 1 || accessState.Value.IsDeleted == 1))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = accessState.Value.IsDeleted == 1
                        ? "This account has been deleted by an administrator."
                        : "This account has been disabled by an administrator."
                }, context.RequestAborted);
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Account access check failed for user {UserId}", id);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Account access service is temporarily unavailable." }, context.RequestAborted);
            return;
        }

        try
        {
            var status = await subscriptions.GetStatusAsync(id.ToString());
            var json = JsonSerializer.SerializeToElement(status);
            var hasAccess = json.ValueKind == JsonValueKind.Object &&
                json.TryGetProperty("has_access", out var access) &&
                (access.ValueKind == JsonValueKind.True || access.ValueKind == JsonValueKind.Number && access.GetInt32() == 1);
            if (!hasAccess)
            {
                if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                {
                    await next(context);
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { success = false, message = "Your subscription has ended. Please renew your plan to add or edit records.", code = "subscription_required" }, context.RequestAborted);
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Subscription access check failed for authenticated user {UserId}", id);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { success = false, message = "Subscription service is temporarily unavailable." }, context.RequestAborted);
            return;
        }
        await next(context);
    }
}
