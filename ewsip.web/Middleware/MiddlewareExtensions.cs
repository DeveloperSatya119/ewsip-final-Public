namespace ewsip.web.Middleware;

public static class MiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLoggingMiddleware(this IApplicationBuilder app) =>
        app.UseMiddleware<RequestLoggingMiddleware>();
}
