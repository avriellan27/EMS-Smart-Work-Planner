using System.Net;
using EMServices.Web.Models.OpsCentre;
using EMServices.Web.Services;
using EMServices.Web.Services.Stubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.OpsCentre;

public sealed class IndexModel(OpsCentreApiClient apiClient, ICurrentUserService currentUserService) : PageModel
{
    public IReadOnlyList<OpsAlertDto> Alerts { get; private set; } = [];
    public IReadOnlyList<OfficerBoardItemDto> Officers { get; private set; } = [];
    public bool HasMoreAlerts { get; private set; }
    public bool LoadFailed { get; private set; }
    public string? ErrorMessage { get; private set; }
    public bool IsSupervisor => currentUserService.Role.Contains("Supervisor", StringComparison.OrdinalIgnoreCase);
    public string TodayLabel => DateTime.Today.ToString("dddd, d MMMM", System.Globalization.CultureInfo.InvariantCulture);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            var alertsTask = apiClient.GetAlertsAsync(cancellationToken: cancellationToken);
            var boardTask = apiClient.GetOfficerBoardAsync(cancellationToken);
            await Task.WhenAll(alertsTask, boardTask);
            var alerts = await alertsTask;
            Alerts = alerts.Items;
            HasMoreAlerts = alerts.HasMore;
            Officers = await boardTask;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            LoadFailed = true;
            ErrorMessage = "We couldn't connect to the Ops Centre service. Please retry.";
        }
    }

    public async Task<IActionResult> OnGetRefreshAlertsAsync(int skip = 0, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await apiClient.GetAlertsAsync(skip, 5, cancellationToken);
            Response.Headers["X-Has-More"] = response.HasMore ? "true" : "false";
            Response.Headers["X-Next-Skip"] = (skip + response.Items.Count).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return RenderAlerts(response.Items);
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Could not load alerts." });
        }
    }

    public async Task<IActionResult> OnGetRefreshBoardAsync(CancellationToken cancellationToken)
    {
        try
        {
            var officers = await apiClient.GetOfficerBoardAsync(cancellationToken);
            return RenderOfficers(officers);
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Could not load the officer board." });
        }
    }

    public async Task<IActionResult> OnPostConvertAsync(
        int id,
        [FromBody] ConvertAlertRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return new JsonResult(await apiClient.ConvertAsync(id, request, cancellationToken));
        }
        catch (OpsCentreApiException exception)
        {
            return ApiError(exception);
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Could not convert this alert. Please try again." });
        }
    }

    public async Task<IActionResult> OnPostDismissAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var alert = await apiClient.DismissAsync(id, cancellationToken);
            return new JsonResult(new { alert.Id });
        }
        catch (OpsCentreApiException exception)
        {
            return ApiError(exception);
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Could not dismiss this alert." });
        }
    }

    public async Task<IActionResult> OnPostUndoDismissAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var alert = await apiClient.UndoDismissAsync(id, cancellationToken);
            return new JsonResult(new { alert.Id });
        }
        catch (OpsCentreApiException exception)
        {
            return ApiError(exception);
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Could not undo this dismissal." });
        }
    }

    private PartialViewResult RenderAlerts(IReadOnlyList<OpsAlertDto> alerts) => new()
    {
        ViewName = "/Pages/OpsCentre/_AlertCard.cshtml",
        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), ModelState) { Model = alerts },
        TempData = TempData
    };

    private PartialViewResult RenderOfficers(IReadOnlyList<OfficerBoardItemDto> officers) => new()
    {
        ViewName = "/Pages/OpsCentre/_OfficerCard.cshtml",
        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), ModelState) { Model = officers },
        TempData = TempData
    };

    private ObjectResult ApiError(OpsCentreApiException exception) =>
        StatusCode((int)exception.StatusCode, new { message = exception.Message, errors = exception.Errors });

    private static bool IsApiFailure(Exception exception) =>
        exception is OpsCentreApiException or HttpRequestException or System.Text.Json.JsonException or TaskCanceledException;

    private static bool IsTransportFailure(Exception exception) =>
        exception is HttpRequestException or System.Text.Json.JsonException or TaskCanceledException;
}
