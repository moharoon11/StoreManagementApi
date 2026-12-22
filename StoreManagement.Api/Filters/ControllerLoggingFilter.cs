using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NLog;

namespace StoreManagement.Api.Filters;

public sealed class ControllerLoggingFilter : IAsyncActionFilter, IAsyncResultFilter
{
    internal const string FailureLoggedItemKey = "ControllerLoggingFailureLogged";
    private const string StartedAtItemKey = "ControllerLoggingStartedAt";
    private static readonly string[] SensitiveNames = ["password", "token", "secret", "apikey", "authorization", "credential"];
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            await next();
            return;
        }

        var startedAt = DateTimeOffset.UtcNow;
        context.HttpContext.Items[StartedAtItemKey] = startedAt;
        var logger = LogManager.GetLogger(action.ControllerTypeInfo.Name);

        logger.Debug("{0} | Received request | request_id: {1}, http_method: {2}, path: {3}, payload: {4}",
            action.ActionName,
            context.HttpContext.TraceIdentifier,
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path.Value,
            System.Text.Json.JsonSerializer.Serialize(BuildPayload(context.ActionArguments)));

        var executed = await next();
        if (executed.Exception is not null && !executed.ExceptionHandled)
        {
            context.HttpContext.Items[FailureLoggedItemKey] = true;
            WriteFailure(context.HttpContext, action, executed.Exception, 500);
        }
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            await next();
            return;
        }

        var executed = await next();
        var statusCode = context.HttpContext.Response.StatusCode;
        var startedAt = context.HttpContext.Items[StartedAtItemKey] as DateTimeOffset?;
        var durationMs = startedAt.HasValue
            ? Math.Round((DateTimeOffset.UtcNow - startedAt.Value).TotalMilliseconds, 2)
            : (double?)null;

        var succeeded = statusCode < StatusCodes.Status400BadRequest;
        var logger = LogManager.GetLogger(action.ControllerTypeInfo.Name);
        if (succeeded)
        {
            logger.Info("{0} | Request completed | status: {1}, duration_ms: {2}", action.ActionName, statusCode, durationMs);
        }
        else
        {
            logger.Error("{0} | Request failed | status: {1}, duration_ms: {2}", action.ActionName, statusCode, durationMs);
        }
    }

    public static void WriteFailure(HttpContext context, ControllerActionDescriptor action, Exception exception, int statusCode)
    {
        LogManager.GetLogger(action.ControllerTypeInfo.Name).Error(exception,
            "{0} | Request exception | request_id: {1}, status: {2}, exception_type: {3}, reason: {4}",
            action.ActionName, context.TraceIdentifier, statusCode, exception.GetType().Name, exception.Message);
    }

    private static object BuildPayload(IDictionary<string, object?> actionArguments) =>
        actionArguments.ToDictionary(pair => pair.Key, pair => SanitizeValue(pair.Key, pair.Value));

    private static object? SanitizeValue(string name, object? value)
    {
        if (IsSensitive(name))
        {
            return "[REDACTED]";
        }

        if (value is IFormFile file)
        {
            return new { file.FileName, file.ContentType, file.Length };
        }

        if (value is null || value is string || value.GetType().IsPrimitive || value is decimal || value is DateTime || value is DateTimeOffset || value is Guid)
        {
            return value;
        }

        try
        {
            var node = JsonSerializer.SerializeToNode(value);
            RedactSensitiveFields(node);
            return node;
        }
        catch
        {
            return "[Payload could not be serialized]";
        }
    }

    private static void RedactSensitiveFields(JsonNode? node)
    {
        if (node is JsonObject jsonObject)
        {
            foreach (var property in jsonObject.ToList())
            {
                if (IsSensitive(property.Key))
                {
                    jsonObject[property.Key] = "[REDACTED]";
                }
                else
                {
                    RedactSensitiveFields(property.Value);
                }
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var item in jsonArray)
            {
                RedactSensitiveFields(item);
            }
        }
    }

    private static bool IsSensitive(string name) =>
        SensitiveNames.Any(sensitive => name.Contains(sensitive, StringComparison.OrdinalIgnoreCase));
}
