using ewsip.domain.Entities;
using ewsip.infrastructure.Persistence;

namespace ewsip.web.Services;

public interface IApplicationLogService
{
    Task LogAsync(
        string level,
        string source,
        string message,
        Exception? exception = null,
        HttpContext? httpContext = null,
        int? statusCode = null,
        CancellationToken cancellationToken = default);
}

public class ApplicationLogService : IApplicationLogService
{
    private readonly ApplicationDbContext _context;

    public ApplicationLogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        string level,
        string source,
        string message,
        Exception? exception = null,
        HttpContext? httpContext = null,
        int? statusCode = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.ApplicationLogs.AddAsync(new ApplicationLog
            {
                Level = Trim(level, 20),
                Source = Trim(source, 200),
                Message = Trim(message, 1000),
                ExceptionType = Trim(exception?.GetType().FullName ?? string.Empty, 300),
                StackTrace = exception?.ToString() ?? string.Empty,
                RequestPath = Trim(httpContext?.Request.Path.Value ?? string.Empty, 500),
                RequestMethod = Trim(httpContext?.Request.Method ?? string.Empty, 20),
                UserName = Trim(httpContext?.User.Identity?.Name ?? string.Empty, 255),
                CorrelationId = Trim(GetCorrelationId(httpContext), 80),
                StatusCode = statusCode ?? httpContext?.Response.StatusCode,
                CreatedOnUtc = DateTime.UtcNow
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Logging must never break the original request path.
        }
    }

    private static string GetCorrelationId(HttpContext? httpContext)
    {
        if (httpContext == null) return string.Empty;
        return httpContext.Response.Headers.TryGetValue("X-Correlation-Id", out var value)
            ? value.ToString()
            : httpContext.TraceIdentifier;
    }

    private static string Trim(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
