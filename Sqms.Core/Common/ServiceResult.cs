namespace Sqms.Core.Common;

public enum ResultStatus
{
    Ok,
    NotFound,   // missing OR not visible to the caller (so ids cannot be probed)
    Forbidden,  // caller can see it, but their role may not do this action
    Invalid     // business rule broken (bad transition, closed query, in use, ...)
}

// Outcome of a service call. Web maps it to views/redirects, Api to status codes.
public class ServiceResult
{
    public ResultStatus Status { get; protected init; }
    public string? Message { get; protected init; }
    public bool Succeeded => Status == ResultStatus.Ok;

    public static ServiceResult Ok() => new() { Status = ResultStatus.Ok };
    public static ServiceResult NotFound() => new() { Status = ResultStatus.NotFound, Message = "Not found." };
    public static ServiceResult Forbidden(string message) => new() { Status = ResultStatus.Forbidden, Message = message };
    public static ServiceResult Invalid(string message) => new() { Status = ResultStatus.Invalid, Message = message };
}

// Same as ServiceResult but also carries data on success (e.g. the created query).
public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data) => new() { Status = ResultStatus.Ok, Data = data };
    public static new ServiceResult<T> NotFound() => new() { Status = ResultStatus.NotFound, Message = "Not found." };
    public static new ServiceResult<T> Forbidden(string message) => new() { Status = ResultStatus.Forbidden, Message = message };
    public static new ServiceResult<T> Invalid(string message) => new() { Status = ResultStatus.Invalid, Message = message };
}
