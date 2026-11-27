using System.Diagnostics;

namespace KodaStore.Api.Middleware;

public sealed class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("HTTP request Cancelled after {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);

            throw;
        }
        catch
        {
            _logger.LogError("HTTP Request terminated unexpectedly after {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);

            throw;
        }
        finally
        {
            stopwatch.Stop();
        }

        var statusCode = context.Response.StatusCode;

        var level = statusCode switch
        {
            >= 500 => LogLevel.Error,
            429 => LogLevel.Warning,
            _ => LogLevel.Information
        };

        _logger.LogInformation("Http {Method} {Path} -> {StatusCode} dalam {ElapsedMs} ms", context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode, stopwatch.ElapsedMilliseconds
            );
    }
}