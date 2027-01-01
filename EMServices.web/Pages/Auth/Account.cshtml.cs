using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// "My account": details, change password, sign out.
public sealed class AccountModel : PageModel
{
    private readonly AccountStore _store;
    public AccountModel(AccountStore store) => _store = store;

    public Account Me { get; set; } = null!;
    public string? BuddyName { get; set; }
    public string? Success { get; set; }

    [BindProperty] public string? CurrentPassword { get; set; }
    [BindProperty] public string? NewPassword { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    private void Load()
    {
        Me = _store.Get(User.UserId())!;
        BuddyName = _store.BuddyName(Me);
    }

    public void OnGet() => Load();

    public IActionResult OnPostChangePassword()
    {
        Load();
        if (string.IsNullOrEmpty(CurrentPassword) || !_store.CheckPassword(Me, CurrentPassword))
            ModelState.AddModelError(nameof(CurrentPassword), "Current password is wrong.");
        if ((NewPassword ?? "").Length < 5)
            ModelState.AddModelError(nameof(NewPassword), "Use at least 5 characters.");
        else if (NewPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(ConfirmPassword), "Passwords do not match.");
        if (!ModelState.IsValid) return Page();

        _store.SetPassword(Me, NewPassword!);
        _store.Log(Me.Name, "Changed own password");
        Success = "Password changed.";
        ModelState.Clear();
        CurrentPassword = NewPassword = ConfirmPassword = null;
        return Page();
    }
}
