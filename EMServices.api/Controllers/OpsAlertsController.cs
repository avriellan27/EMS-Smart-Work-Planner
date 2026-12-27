using EMServices.Api.Dtos;
using EMServices.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

[ApiController]
[Route("api/ops-alerts")]
public sealed class OpsAlertsController(IOpsAlertService opsAlertService, IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<OpsAlertListResponse>> GetAlerts(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await opsAlertService.GetAlertsAsync(skip, take, cancellationToken);
        return result.Succeeded
            ? Ok(result.Value)
            : StatusCode(result.StatusCode, new OpsAlertErrorResponse(result.Message!, result.Errors));
    }

    [HttpGet("board")]
    public async Task<ActionResult<IReadOnlyList<OfficerBoardItemDto>>> GetBoard(CancellationToken cancellationToken) =>
        Ok(await opsAlertService.GetOfficerBoardAsync(cancellationToken));

    [HttpPost("{id:int}/convert")]
    public async Task<ActionResult<ConvertAlertResponse>> Convert(
        int id,
        ConvertAlertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await opsAlertService.ConvertAsync(id, request, cancellationToken);
        return result.Succeeded
            ? Ok(result.Value)
            : StatusCode(result.StatusCode, new OpsAlertErrorResponse(result.Message!, result.Errors));
    }

    [HttpPost("{id:int}/dismiss")]
    public ActionResult<OpsAlertDto> Dismiss(int id)
    {
        var result = opsAlertService.Dismiss(id);
        return result.Succeeded
            ? Ok(result.Value)
            : StatusCode(result.StatusCode, new OpsAlertErrorResponse(result.Message!, result.Errors));
    }

    [HttpPost("{id:int}/undo-dismiss")]
    public ActionResult<OpsAlertDto> UndoDismiss(int id)
    {
        var result = opsAlertService.UndoDismiss(id);
        return result.Succeeded
            ? Ok(result.Value)
            : StatusCode(result.StatusCode, new OpsAlertErrorResponse(result.Message!, result.Errors));
    }

    [HttpPost("demo")]
    public ActionResult<OpsAlertDto> CreateDemoAlert()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound(new OpsAlertErrorResponse("Demo alerts are only available in Development."));
        }

        return Ok(opsAlertService.CreateDemoAlert());
    }
}
