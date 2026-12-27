namespace EMServices.Api.Dtos;

public sealed record OpsAlertListResponse(
    IReadOnlyList<OpsAlertDto> Items,
    int Skip,
    int Take,
    bool HasMore);
