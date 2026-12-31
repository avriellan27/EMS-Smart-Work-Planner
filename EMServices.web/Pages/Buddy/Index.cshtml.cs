using EMServices.Web.Models.Buddy;
using EMServices.Web.Services.Buddy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Buddy;

public sealed class IndexModel(BuddyApiClient buddyApiClient) : PageModel
{
    // Demo only: lets you view the page as the buddy until login is ready
    [BindProperty(Name = "as", SupportsGet = true)]
    public string Officer { get; set; } = "Ashton";

    public BuddyBoard? Board { get; private set; }

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public bool IsWarning { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Board = await buddyApiClient.GetBoardAsync(Officer, cancellationToken);

    public Task<IActionResult> OnPostTaskAsync(int? taskId, string? note) =>
        SendAsync("task", new { officer = Officer, taskId, note }, "Request sent to your buddy.");

    public Task<IActionResult> OnPostDayAsync(string? note) =>
        SendAsync("day", new { officer = Officer, note }, "Today's tasks sent to your buddy.");

    public Task<IActionResult> OnPostRespondAsync(int requestId, bool accept) =>
        SendAsync("respond", new { officer = Officer, requestId, accept },
            accept ? "Task accepted." : "Task declined.");

    public Task<IActionResult> OnPostTimeoutAsync(int requestId) =>
        SendAsync("timeout", new { officer = Officer, requestId }, "Task returned to you.");

    public Task<IActionResult> OnPostResetAsync() =>
        SendAsync("reset", new { }, "Demo data reset.");

    private async Task<IActionResult> SendAsync(string action, object body, string success)
    {
        var error = await buddyApiClient.PostAsync(action, body);
        Message = error ?? success;
        IsWarning = error is not null;
        return RedirectToPage(new { @as = Officer });
    }
}
