namespace EMServices.Api.Services;

public sealed record OpsAlertServiceResult<T>(
    T? Value,
    int StatusCode,
    string? Message = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => StatusCode is >= 200 and < 300;

    public static OpsAlertServiceResult<T> Success(T value) => new(value, 200);

    public static OpsAlertServiceResult<T> Failure(
        int statusCode,
        string message,
        IReadOnlyDictionary<string, string[]>? errors = null) => new(default, statusCode, message, errors);
}
