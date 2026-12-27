using EMServices.Api.Dtos;

namespace EMServices.Api.Services;

public interface IOpsAlertService
{
    Task<OpsAlertServiceResult<OpsAlertListResponse>> GetAlertsAsync(int skip, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OfficerBoardItemDto>> GetOfficerBoardAsync(CancellationToken cancellationToken = default);
    Task<OpsAlertServiceResult<ConvertAlertResponse>> ConvertAsync(int id, ConvertAlertRequest request, CancellationToken cancellationToken = default);
    OpsAlertServiceResult<OpsAlertDto> Dismiss(int id);
    OpsAlertServiceResult<OpsAlertDto> UndoDismiss(int id);
    OpsAlertDto CreateDemoAlert();
}
