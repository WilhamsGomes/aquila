using System.Diagnostics;
using Aquila.Api.Authorization;
using Aquila.Api.Errors;

namespace Aquila.Api.Logging;

public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMs = Math.Round(Stopwatch.GetElapsedTime(start).TotalMilliseconds, 1);
            var status = context.RequestAborted.IsCancellationRequested
                ? ApiExceptionHandler.ClientClosedRequest
                : context.Response.StatusCode;
            var level = status >= StatusCodes.Status500InternalServerError ? LogLevel.Warning : LogLevel.Information;

            logger.Log(
                level,
                "HTTP {Method} {Path} respondeu {StatusCode} em {ElapsedMs} ms (usuário {UserId})",
                context.Request.Method,
                context.Request.Path.Value,
                status,
                elapsedMs,
                context.User.GetUserId()?.ToString() ?? "anônimo");
        }
    }
}
