using EMServices.Web.Models.Buddy;
using EMServices.Web.Services.Buddy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Buddy;

public sealed class IndexModel(BuddyApiClient buddyApiClient) : PageModel
{
    // The signed in user's name (from the login cookie)
    private string Officer => User.Identity!.Name!;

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

    private async Task<IActionResult> SendAsync(string action, object body, string success)
    {
        var error = await buddyApiClient.PostAsync(action, body);
        Message = error ?? success;
        IsWarning = error is not null;
        return RedirectToPage();
    }
}
