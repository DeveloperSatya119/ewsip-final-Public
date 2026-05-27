namespace ewsip.application.Common;

public class OperationResult<T> : OperationResult
{
    public T? Data { get; init; }

    public static OperationResult<T> Success(T data, string message = "") => new() { Succeeded = true, Data = data, Message = message };
    public new static OperationResult<T> Failure(string message) => new() { Succeeded = false, Message = message };
}
