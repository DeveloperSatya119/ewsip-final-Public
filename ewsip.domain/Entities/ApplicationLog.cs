using ewsip.domain.Common;

namespace ewsip.domain.Entities;

public class ApplicationLog : BaseEntity
{
    public string Level { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public string StackTrace { get; set; } = string.Empty;
    public string RequestPath { get; set; } = string.Empty;
    public string RequestMethod { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public int? StatusCode { get; set; }
}
