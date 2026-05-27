namespace ewsip.web.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ewsip.web.Services.IApplicationLogService applicationLogService)
    {
        var correlationId = Guid.NewGuid().ToString("N")[..8];
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        _logger.LogInformation("Request {CorrelationId} {Method} {Path}", correlationId, context.Request.Method, context.Request.Path);
        try
        {
            await _next(context);
            if (context.Response.StatusCode >= 400)
            {
                var level = context.Response.StatusCode >= 500 ? "Error" : "Warning";
                await applicationLogService.LogAsync(
                    level,
                    nameof(RequestLoggingMiddleware),
                    $"HTTP {context.Response.StatusCode} for {context.Request.Method} {context.Request.Path}",
                    httpContext: context,
                    statusCode: context.Response.StatusCode);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception {CorrelationId} {Method} {Path}", correlationId, context.Request.Method, context.Request.Path);
            await applicationLogService.LogAsync(
                "Error",
                nameof(RequestLoggingMiddleware),
                "Unhandled request exception.",
                exception,
                context,
                500);
            throw;
        }
    }
}
