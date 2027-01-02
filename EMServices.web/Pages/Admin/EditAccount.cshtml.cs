using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Admin;

// Admin fixes one account: unlock, reset password, correct name, change role.
public sealed class EditAccountModel(AccountApiClient api) : PageModel
{
    public Account Target { get; set; } = null!;
    public bool IsSelf => Target.Id == User.UserId();
    public string? TempPassword { get; set; }

    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Role { get; set; }

    private async Task<bool> LoadAsync(int id)
    {
        var a = await api.GetAsync(id);
        if (a is null) return false;
        Target = a;
        return true;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Admin/Index");
        Name = Target.Name;
        Role = Target.Role;
        return Page();
    }

    public async Task<IActionResult> OnPostUnlockAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Admin/Index");
        await api.UnlockAsync(id);
        await api.LogAsync(User.Identity!.Name!, $"Unlocked account: {Target.Name}");
        TempData["Done"] = $"{Target.Name}'s account is unlocked.";
        return RedirectToPage("/Admin/Index");
    }

    public async Task<IActionResult> OnPostResetPasswordAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Admin/Index");
        // Temporary password, shown once. The user should change it on My Account.
        var (temp, _) = await api.ResetPasswordAsync(id);
        TempPassword = temp;
        await api.LogAsync(User.Identity!.Name!, $"Reset password for: {Target.Name}");
        await LoadAsync(id);
        Name = Target.Name;
        Role = Target.Role;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id)
    {
        if (!await LoadAsync(id)) return RedirectToPage("/Admin/Index");
        var newName = (Name ?? "").Trim();
        if (Role is null || !Roles.All.Contains(Role))
            ModelState.AddModelError(nameof(Role), "Choose a role.");
        else if (IsSelf && Role != Target.Role)
            ModelState.AddModelError(nameof(Role), "You can't change your own role.");
        if (!ModelState.IsValid) return Page();

        var changes = new List<string>();
        if (newName != Target.Name) changes.Add($"name {Target.Name} to {newName}");
        if (Role != Target.Role) changes.Add($"role {Roles.Display(Target.Role)} to {Roles.Display(Role!)}");
        if (changes.Count == 0) return RedirectToPage("/Admin/Index");

        var error = await api.UpdateAsync(id, newName, Role!); // also removes an officer's buddy pair if the role changes
        if (error is not null)
        {
            ModelState.AddModelError(error.Contains("role") ? nameof(Role) : nameof(Name), error);
            return Page();
        }
        await api.LogAsync(User.Identity!.Name!, $"Fixed account: {string.Join(", ", changes)}");
        TempData["Done"] = $"Saved. {newName}'s account was updated.";
        return RedirectToPage("/Admin/Index");
    }
}
