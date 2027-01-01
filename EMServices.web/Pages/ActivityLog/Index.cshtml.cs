using EMServices.Web.Models.ActivityLog;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.ActivityLog;

// Supervisor and admin only (see Program.cs).
public sealed class IndexModel(AccountApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<ActivityEntry> Rows { get; set; } = [];

    public async Task OnGetAsync() => Rows = await api.ActivityAsync(Q);
}
