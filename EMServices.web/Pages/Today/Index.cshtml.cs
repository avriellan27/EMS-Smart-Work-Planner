using System.Globalization;
using EMServices.Web.Models.Today;
using EMServices.Web.Services.Today;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Today;

public sealed class IndexModel(TodayApiClient todayApiClient) : PageModel
{
    public TodayPlanResponse? Plan { get; private set; }

    public bool LoadFailed { get; private set; }

    public string DateSubtitle { get; private set; } = DateTime.Today.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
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

    public static string FormatTime(string value) =>
        DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time.ToString("h:mm tt", CultureInfo.InvariantCulture)
            : value;

    public static string FormatLunchStart(string value) =>
        DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time.ToString("h:mm", CultureInfo.InvariantCulture)
            : value;
}
