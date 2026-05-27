namespace ewsip.application.Common;

public class OperationResult
{
    public bool Succeeded { get; init; }
    public string Message { get; init; } = string.Empty;

    public static OperationResult Success(string message = "") => new() { Succeeded = true, Message = message };
    public static OperationResult Failure(string message) => new() { Succeeded = false, Message = message };
}
