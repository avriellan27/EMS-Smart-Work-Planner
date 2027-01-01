using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Officers;

public sealed class AssignBuddyModel : PageModel
{
    private readonly AccountStore _store;
    public AssignBuddyModel(AccountStore store) => _store = store;

    public Account Officer { get; set; } = null!;
    public List<Account> Others { get; set; } = new();

    [BindProperty] public int? BuddyId { get; set; }
    [BindProperty] public bool Understand { get; set; }

    public string? BuddyOf(Account a) => _store.BuddyName(a);

    private bool Load(int id)
    {
        var o = _store.Get(id);
        if (o is null || o.Role != Roles.Officer) return false;
        Officer = o;
        Others = _store.All().Where(a => a.Role == Roles.Officer && a.Id != id).ToList();
        return true;
    }

    // Pairs that will break if Officer and the chosen buddy are paired
    public List<string> BrokenPairs(Account chosen)
    {
        var list = new List<string>();
        foreach (var a in new[] { Officer, chosen })
            if (a.BuddyId is int bid && bid != (a == Officer ? chosen.Id : Officer.Id) && _store.Get(bid) is Account old)
                list.Add($"{old.Name} will lose {a.Name} as buddy.");
        return list;
    }

    public IActionResult OnGet(int id)
    {
        if (!Load(id)) return RedirectToPage("/Officers/Index");
        BuddyId = Officer.BuddyId;
        return Page();
    }

    public IActionResult OnPost(int id)
    {
        if (!Load(id)) return RedirectToPage("/Officers/Index");
        var chosen = BuddyId is int b ? _store.Get(b) : null;
        if (chosen is null || chosen.Role != Roles.Officer || chosen.Id == Officer.Id)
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

        _store.PairBuddies(Officer, chosen);
        // Teammates: send a notification to both officers here when notifications are merged.
        _store.Log(User.Identity!.Name!, $"Assigned buddy: {Officer.Name} and {chosen.Name}");
        TempData["Done"] = $"{Officer.Name} and {chosen.Name} are now each other's buddy.";
        return RedirectToPage("/Officers/Index");
    }
}
