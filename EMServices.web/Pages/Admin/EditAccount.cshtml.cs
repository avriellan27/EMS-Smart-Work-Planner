using System.Security.Cryptography;
using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Admin;

// Admin fixes one account: unlock, reset password, correct name, change role.
public sealed class EditAccountModel : PageModel
{
    private readonly AccountStore _store;
    public EditAccountModel(AccountStore store) => _store = store;

    public Account Target { get; set; } = null!;
    public bool IsSelf => Target.Id == User.UserId();
    public string? TempPassword { get; set; }

    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Role { get; set; }

    private bool Load(int id)
    {
        var a = _store.Get(id);
        if (a is null) return false;
        Target = a;
        return true;
    }

    public IActionResult OnGet(int id)
    {
        if (!Load(id)) return RedirectToPage("/Admin/Index");
        Name = Target.Name;
        Role = Target.Role;
        return Page();
    }

    public IActionResult OnPostUnlock(int id)
    {
        if (!Load(id)) return RedirectToPage("/Admin/Index");
        _store.Update(Target, a => { a.LockedUntil = null; a.FailedAttempts = 0; });
        _store.Log(User.Identity!.Name!, $"Unlocked account: {Target.Name}");
        TempData["Done"] = $"{Target.Name}'s account is unlocked.";
        return RedirectToPage("/Admin/Index");
    }

    public IActionResult OnPostResetPassword(int id)
    {
        if (!Load(id)) return RedirectToPage("/Admin/Index");
        // Temporary password, shown once. The user should change it on their Account page.
        TempPassword = "ems" + RandomNumberGenerator.GetInt32(10000, 100000);
        _store.SetPassword(Target, TempPassword);
        _store.Update(Target, a => { a.LockedUntil = null; a.FailedAttempts = 0; });
        _store.Log(User.Identity!.Name!, $"Reset password for: {Target.Name}");
        Name = Target.Name;
        Role = Target.Role;
        return Page();
    }

    public IActionResult OnPostSave(int id)
    {
        if (!Load(id)) return RedirectToPage("/Admin/Index");
        var newName = (Name ?? "").Trim();
        if (newName.Length < 2)
            ModelState.AddModelError(nameof(Name), "Enter a name of at least 2 characters.");
        else if (_store.Find(newName) is Account other && other.Id != Target.Id)
            ModelState.AddModelError(nameof(Name), "Another account already uses this name.");
        if (Role is null || !Roles.All.Contains(Role))
            ModelState.AddModelError(nameof(Role), "Choose a role.");
        else if (IsSelf && Role != Target.Role)
            ModelState.AddModelError(nameof(Role), "You can't change your own role.");
        if (!ModelState.IsValid) return Page();

        var changes = new List<string>();
        if (newName != Target.Name) changes.Add($"name {Target.Name} to {newName}");
        if (Role != Target.Role)
        {
            changes.Add($"role {Roles.Display(Target.Role)} to {Roles.Display(Role!)}");
            if (Target.Role == Roles.Officer) _store.ClearBuddy(Target); // only officers have buddies
        }
        if (changes.Count == 0) return RedirectToPage("/Admin/Index");

        _store.Update(Target, a => { a.Name = newName; a.Role = Role!; });
        _store.Log(User.Identity!.Name!, $"Fixed account: {string.Join(", ", changes)}");
        TempData["Done"] = $"Saved. {Target.Name}'s account was updated.";
        return RedirectToPage("/Admin/Index");
    }
}
