namespace EMServices.Api.Dtos;

public sealed record ConvertAlertResponse(
    OpsAlertDto Alert,
    int? TaskId,
    bool IsConverted,
    string? Warning);
