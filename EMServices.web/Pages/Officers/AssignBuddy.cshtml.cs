using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Officers;

public sealed class AssignBuddyModel(AccountApiClient api) : PageModel
{
    public Account Officer { get; set; } = null!;
    public List<Account> Others { get; set; } = [];

    [BindProperty] public int? BuddyId { get; set; }
    [BindProperty] public bool Understand { get; set; }

    public string? BuddyOf(Account a) => a.BuddyName;

    private async Task<bool> LoadAsync(int id)
    {
        var all = await api.AllAsync();
        var o = all.FirstOrDefault(a => a.Id == id);
        if (o is null || o.Role != Roles.Officer) return false;
        Officer = o;
        Others = all.Where(a => a.Role == Roles.Officer && a.Id != id).ToList();
        return true;
    }

    // Pairs that will break if Officer and the chosen buddy are paired
    public List<string> BrokenPairs(Account chosen)
    {
        var list = new List<string>();
        if (Officer.BuddyName is string ob && Officer.BuddyId != chosen.Id) list.Add($"{ob} will lose {Officer.Name} as buddy.");
        if (chosen.BuddyName is string cb && chosen.BuddyId != Officer.Id) list.Add($"{cb} will lose {chosen.Name} as buddy.");
        return list;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Officers/Index");
        BuddyId = Officer.BuddyId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Officers/Index");
        var chosen = Others.FirstOrDefault(a => a.Id == BuddyId);
        if (chosen is null)
        {
            ModelState.AddModelError(nameof(BuddyId), "Choose an officer.");
            return Page();
        }
        if (chosen.BuddyId == Officer.Id) return RedirectToPage("/Officers/Index");

        if (BrokenPairs(chosen).Count > 0 && !Understand)
        {
            ModelState.AddModelError(nameof(Understand), "Tick \"I understand\" to change the existing pairs.");
            return Page();
        }

        var error = await api.PairBuddiesAsync(Officer.Id, chosen.Id);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(BuddyId), error);
            return Page();
        }
        // Teammates: send a notification to both officers here when notifications are merged.
        await api.LogAsync(User.Identity!.Name!, $"Assigned buddy: {Officer.Name} and {chosen.Name}");
        TempData["Done"] = $"{Officer.Name} and {chosen.Name} are now each other's buddy.";
        return RedirectToPage("/Officers/Index");
    }
}
