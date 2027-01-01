using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// 3 steps: find account, verify code, set new password.
public sealed class ForgotPasswordModel : PageModel
{
    private readonly AccountStore _store;
    private readonly bool _demoMode;

    public ForgotPasswordModel(AccountStore store, IConfiguration config)
    {
        _store = store;
        _demoMode = config.GetValue("DemoMode", true);
    }

    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Code { get; set; }
    [BindProperty] public string? NewPassword { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    public int Step { get; set; } = 1;
    public string AccountName { get; set; } = "";
    public string? DemoCode { get; set; }

    private const string VerifiedKey = "reset.verifiedUser";

    public void OnGet()
    {
        HttpContext.Session.Remove(VerifiedKey);
        VerificationCode.Clear(HttpContext.Session);
    }

    // Step 1
    public IActionResult OnPostFind()
    {
        if (string.IsNullOrWhiteSpace(Name))
            ModelState.AddModelError(nameof(Name), "Enter the name you use to sign in.");
        else if (_store.Find(Name) is null)
            ModelState.AddModelError(nameof(Name), "No account found with that name.");
        if (!ModelState.IsValid) return Page();

        var account = _store.Find(Name!)!;
        VerificationCode.Start(HttpContext.Session, account.Id, VerificationCode.Reset);
        return ShowStep(2, account.Id);
    }

    // Step 2
    public IActionResult OnPostVerify()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Reset);
        var error = VerificationCode.Check(HttpContext.Session, VerificationCode.Reset, Code, out var restart);
        if (restart) return RedirectToPage();
        if (error is not null)
        {
            ModelState.AddModelError(nameof(Code), error);
            return ShowStep(2, id!.Value);
        }
        VerificationCode.Clear(HttpContext.Session);
        HttpContext.Session.SetInt32(VerifiedKey, id!.Value);
        return ShowStep(3, id.Value);
    }

    public IActionResult OnPostResend()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Reset);
        if (id is null) return RedirectToPage();
        VerificationCode.Start(HttpContext.Session, id.Value, VerificationCode.Reset);
        return ShowStep(2, id.Value);
    }

    // Step 3
    public IActionResult OnPostReset()
    {
        var id = HttpContext.Session.GetInt32(VerifiedKey);
        var account = id is int i ? _store.Get(i) : null;
        if (account is null) return RedirectToPage();

        if ((NewPassword ?? "").Length < 5)
            ModelState.AddModelError(nameof(NewPassword), "Use at least 5 characters.");
        else if (NewPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(ConfirmPassword), "Passwords do not match.");
        if (!ModelState.IsValid) return ShowStep(3, account.Id);

        _store.SetPassword(account, NewPassword!);
        _store.Update(account, a => { a.FailedAttempts = 0; a.LockedUntil = null; }); // also unlocks
        _store.Log(account.Name, "Password reset");
        HttpContext.Session.Remove(VerifiedKey);
        return RedirectToPage("/Auth/Index", new { reason = "updated" });
    }

    private IActionResult ShowStep(int step, int accountId)
    {
        Step = step;
        AccountName = _store.Get(accountId)?.Name ?? "";
        DemoCode = step == 2 && _demoMode ? VerificationCode.DemoCode(HttpContext.Session) : null;
        return Page();
    }
}
