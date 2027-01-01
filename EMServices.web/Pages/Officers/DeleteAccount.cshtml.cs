using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Officers;

public sealed class DeleteAccountModel : PageModel
{
    private readonly AccountStore _store;
    public DeleteAccountModel(AccountStore store) => _store = store;

    public Account Officer { get; set; } = null!;
    public string? BuddyName { get; set; }
    public List<Account> Others { get; set; } = new();

    [BindProperty] public int? ReassignToId { get; set; }
    [BindProperty] public bool Understand { get; set; }

    private bool Load(int id)
    {
        var o = _store.Get(id);
        if (o is null || o.Role != Roles.Officer) return false; // supervisors and admins can't be deleted here
        Officer = o;
        BuddyName = _store.BuddyName(o);
        Others = _store.All().Where(a => a.Role == Roles.Officer && a.Id != id).ToList();
        return true;
    }

    public IActionResult OnGet(int id)
    {
        if (!Load(id)) return RedirectToPage("/Officers/Index");
        ReassignToId = Officer.BuddyId;
        return Page();
    }

    public IActionResult OnPost(int id)
    {
        if (!Load(id)) return RedirectToPage("/Officers/Index");
        var target = ReassignToId is int t ? _store.Get(t) : null;
        if (target is null || target.Role != Roles.Officer || target.Id == Officer.Id)
            ModelState.AddModelError(nameof(ReassignToId), "Choose who takes over their open tasks.");
        if (!Understand)
            ModelState.AddModelError(nameof(Understand), "Tick the box to confirm.");
        if (!ModelState.IsValid) return Page();

        // Teammates (tasks): move this officer's open tasks to target here when tasks are merged.
        var name = Officer.Name;
        _store.Delete(Officer);
        _store.Log(User.Identity!.Name!, $"Deleted account: {name} (open tasks to {target!.Name})");
        TempData["Done"] = $"{name}'s account was deleted.";
        return RedirectToPage("/Officers/Index");
    }
}
