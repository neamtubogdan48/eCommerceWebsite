using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ECommerceWebsite.Middleware;

// Handles unhandled exceptions and returns a generic 500 response payload
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // Executes the middleware pipeline and catches unhandled exceptions
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception.");

            if (context.Response.HasStarted)
            {
                throw;
            }

            // Clear the response and return a generic error payload
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            // Avoid leaking internal details in the API response body
            var payload = JsonSerializer.Serialize(new { error = "Internal Server Error" });
            await context.Response.WriteAsync(payload);
        }
    }
}
