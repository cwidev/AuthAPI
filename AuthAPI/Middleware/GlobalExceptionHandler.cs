using AuthAPI.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace AuthAPI.Middleware
{

    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken ct)
        {
            var statusCode = exception switch
            {
                AppException ex => ex.StatusCode,
                _ => StatusCodes.Status500InternalServerError
            };

            var message = exception switch
            {
                AppException ex => ex.Message,
                _ => "An unexpected error occurred"
            };

            // Only log server errors — 4xx are expected user errors, not bugs
            if (statusCode >= 500)
                logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                    httpContext.Request.Method,
                    httpContext.Request.Path);

            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/json";

            await httpContext.Response.WriteAsJsonAsync(new { message }, ct);

            return true;
        }
    }
}
