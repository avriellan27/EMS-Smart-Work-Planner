using System.Globalization;
using EMServices.Web.Models.Today;
using EMServices.Web.Services.Today;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Today;

public sealed class IndexModel(TodayApiClient todayApiClient) : PageModel
{
    private const string ToastMessageKey = "ToastMessage";
    private const string ToastTypeKey = "ToastType";

    public TodayPlanResponse? Plan { get; private set; }

    public bool LoadFailed { get; private set; }

    public string DateSubtitle { get; private set; } = DateTime.Today.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);

    public string? ToastMessage { get; private set; }

    public string ToastType { get; private set; } = "success";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ToastMessage = TempData[ToastMessageKey] as string;
        ToastType = TempData[ToastTypeKey] as string ?? "success";

        Plan = await todayApiClient.GetTodayPlanAsync(cancellationToken);
        if (Plan is null)
        {
            LoadFailed = true;
            return;
        }

        if (DateOnly.TryParseExact(Plan.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var planDate))
        {
            DateSubtitle = planDate.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
        }
    }

    public async Task<IActionResult> OnPostMoveAsync(int taskId, string direction, CancellationToken cancellationToken)
    {
        var result = await todayApiClient.MoveTaskAsync(taskId, direction, cancellationToken);

        TempData[ToastMessageKey] = result.Message;
        TempData[ToastTypeKey] = result.Outcome switch
        {
            MoveOutcome.Moved => "success",
            MoveOutcome.Rejected => "warning",
            _ => "error"
        };

        return RedirectToPage();
    }

    public static string FormatTime(string value) =>
        DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time.ToString("h:mm tt", CultureInfo.InvariantCulture)
            : value;

    public static string FormatLunchStart(string value) =>
        DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time.ToString("h:mm", CultureInfo.InvariantCulture)
            : value;

    public static string FormatHours(double value) =>
        value == 1
            ? "1 hour"
            : $"{value.ToString("0.##", CultureInfo.InvariantCulture)} hours";

    public static string FormatCategory(string value) =>
        value == "ResidentUrgent" ? "Resident Urgent" : value;
}