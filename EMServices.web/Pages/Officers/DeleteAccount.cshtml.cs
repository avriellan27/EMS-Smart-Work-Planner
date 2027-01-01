using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Officers;

public sealed class DeleteAccountModel(AccountApiClient api) : PageModel
{
    public Account Officer { get; set; } = null!;
    public string? BuddyName => Officer.BuddyName;
    public List<Account> Others { get; set; } = [];

    [BindProperty] public int? ReassignToId { get; set; }
    [BindProperty] public bool Understand { get; set; }

    private async Task<bool> LoadAsync(int id)
    {
        var all = await api.AllAsync();
        var o = all.FirstOrDefault(a => a.Id == id);
        if (o is null || o.Role != Roles.Officer) return false; // supervisors and admins can't be deleted here
        Officer = o;
        Others = all.Where(a => a.Role == Roles.Officer && a.Id != id).ToList();
        return true;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Officers/Index");
        ReassignToId = Officer.BuddyId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Officers/Index");
        var target = Others.FirstOrDefault(a => a.Id == ReassignToId);
        if (target is null)
            ModelState.AddModelError(nameof(ReassignToId), "Choose who takes over their open tasks.");
        if (!Understand)
            ModelState.AddModelError(nameof(Understand), "Tick the box to confirm.");
        if (!ModelState.IsValid) return Page();

        // Teammates (tasks): move this officer's open tasks to target here when tasks are merged.
        var error = await api.DeleteAsync(Officer.Id);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(ReassignToId), error);
            return Page();
        }
        await api.LogAsync(User.Identity!.Name!, $"Deleted account: {Officer.Name} (open tasks to {target!.Name})");
        TempData["Done"] = $"{Officer.Name}'s account was deleted.";
        return RedirectToPage("/Officers/Index");
    }
}
