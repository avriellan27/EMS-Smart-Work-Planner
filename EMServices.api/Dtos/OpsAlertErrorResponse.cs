namespace EMServices.Api.Dtos;

public sealed record OpsAlertErrorResponse(
    string Message,
    IReadOnlyDictionary<string, string[]>? Errors = null);
