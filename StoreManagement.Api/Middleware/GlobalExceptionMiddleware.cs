using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Controllers;
using NLog;
using StoreManagement.Api.Filters;
using StoreManagement.Api.Helpers;

namespace StoreManagement.Api.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
                var response = CreateErrorResponse(ex);

                if (context.Items[ControllerLoggingFilter.FailureLoggedItemKey] is not true &&
                    context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is { } action)
                {
                    LogManager.GetLogger(action.ControllerTypeInfo.Name).Error(ex,
                        "{0} | Request exception | request_id: {1}, status: {2}, exception_type: {3}, reason: {4}",
                        action.ActionName, context.TraceIdentifier, (int)response.StatusCode,
                        ex.GetType().Name, ex.Message);
                }

                await HandleExceptionAsync(context, response);
            }
        }

        private static (HttpStatusCode StatusCode, ApiResponse Response) CreateErrorResponse(Exception exception)
        {
            return exception switch
            {
                KeyNotFoundException => (HttpStatusCode.NotFound, ApiResponse.ErrorResult(exception.Message)),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, ApiResponse.ErrorResult(exception.Message)),
                InvalidOperationException => (HttpStatusCode.BadRequest, ApiResponse.ErrorResult(exception.Message)),
                ArgumentException => (HttpStatusCode.BadRequest, ApiResponse.ErrorResult(exception.Message)),
                BadHttpRequestException => (HttpStatusCode.BadRequest, ApiResponse.ErrorResult(exception.Message)),
                _ => (HttpStatusCode.InternalServerError, ApiResponse.ErrorResult("An unexpected server error occurred."))
            };
        }

        private static Task HandleExceptionAsync(HttpContext context, (HttpStatusCode StatusCode, ApiResponse Response) response)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)response.StatusCode;

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            return context.Response.WriteAsync(JsonSerializer.Serialize(response.Response, jsonOptions));
        }
    }
}
