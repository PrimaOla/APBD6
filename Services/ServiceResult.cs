namespace APBD6.Services;

public enum ServiceResultStatus
{
    Ok,
    Created,
    BadRequest,
    NotFound,
    Conflict
}

public sealed record ServiceResult<T>(
    ServiceResultStatus Status,
    T? Value = default,
    string? Error = null)
{
    public static ServiceResult<T> Ok(T value) => new(ServiceResultStatus.Ok, value);

    public static ServiceResult<T> Created(T value) => new(ServiceResultStatus.Created, value);

    public static ServiceResult<T> BadRequest(string error) => new(ServiceResultStatus.BadRequest, Error: error);

    public static ServiceResult<T> NotFound(string error) => new(ServiceResultStatus.NotFound, Error: error);

    public static ServiceResult<T> Conflict(string error) => new(ServiceResultStatus.Conflict, Error: error);
}
