using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// "My Account": details, change password, sign out.
public sealed class AccountModel(AccountApiClient api) : PageModel
{
    public Account Me { get; set; } = null!;
    public string? BuddyName => Me.BuddyName;
    public string? Success { get; set; }

    [BindProperty] public string? CurrentPassword { get; set; }
    [BindProperty] public string? NewPassword { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    private async Task LoadAsync() => Me = (await api.GetAsync(User.UserId()))!;

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostChangePasswordAsync()
    {
        await LoadAsync();
        if (string.IsNullOrEmpty(CurrentPassword) || !await api.CheckPasswordAsync(Me.Id, CurrentPassword))
            ModelState.AddModelError(nameof(CurrentPassword), "Current password is wrong.");
        if ((NewPassword ?? "").Length < 5)
            ModelState.AddModelError(nameof(NewPassword), "Use at least 5 characters.");
        else if (NewPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(ConfirmPassword), "Passwords do not match.");
        if (!ModelState.IsValid) return Page();

        await api.SetPasswordAsync(Me.Id, NewPassword!);
        await api.LogAsync(Me.Name, "Changed own password");
        Success = "Password changed.";
        ModelState.Clear();
        CurrentPassword = NewPassword = ConfirmPassword = null;
        return Page();
    }
}
