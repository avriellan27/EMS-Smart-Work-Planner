using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// 3 steps: find account, verify code, set new password.
public sealed class ForgotPasswordModel(AccountApiClient api, IConfiguration config) : PageModel
{
    private readonly bool _demoMode = config.GetValue("DemoMode", true);
    private const string VerifiedKey = "reset.verifiedUser";

    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Code { get; set; }
    [BindProperty] public string? NewPassword { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    public int Step { get; set; } = 1;
    public string AccountName { get; set; } = "";
    public string? DemoCode { get; set; }

    public void OnGet()
    {
        HttpContext.Session.Remove(VerifiedKey);
        VerificationCode.Clear(HttpContext.Session);
    }

    // Step 1
    public async Task<IActionResult> OnPostFindAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ModelState.AddModelError(nameof(Name), "Enter the name you use to sign in.");
            return Page();
        }
        var account = await api.FindAsync(Name);
        if (account is null)
        {
            ModelState.AddModelError(nameof(Name), "No account found with that name.");
            return Page();
        }
        VerificationCode.Start(HttpContext.Session, account.Id, VerificationCode.Reset);
        return await ShowStepAsync(2, account.Id);
    }

    // Step 2
    public async Task<IActionResult> OnPostVerifyAsync()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Reset);
        var error = VerificationCode.Check(HttpContext.Session, VerificationCode.Reset, Code, out var restart);
        if (restart) return RedirectToPage();
        if (error is not null)
        {
            ModelState.AddModelError(nameof(Code), error);
            return await ShowStepAsync(2, id!.Value);
        }
        VerificationCode.Clear(HttpContext.Session);
        HttpContext.Session.SetInt32(VerifiedKey, id!.Value);
        return await ShowStepAsync(3, id.Value);
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Reset);
        if (id is null) return RedirectToPage();
        VerificationCode.Start(HttpContext.Session, id.Value, VerificationCode.Reset);
        return await ShowStepAsync(2, id.Value);
    }

    // Step 3
    public async Task<IActionResult> OnPostResetAsync()
    {
        var id = HttpContext.Session.GetInt32(VerifiedKey);
        var account = id is int i ? await api.GetAsync(i) : null;
        if (account is null) return RedirectToPage();

        if ((NewPassword ?? "").Length < 5)
            ModelState.AddModelError(nameof(NewPassword), "Use at least 5 characters.");
        else if (NewPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(ConfirmPassword), "Passwords do not match.");
        if (!ModelState.IsValid) return await ShowStepAsync(3, account.Id);

        var error = await api.SetPasswordAsync(account.Id, NewPassword!); // also unlocks the account
        if (error is not null)
        {
            ModelState.AddModelError(nameof(NewPassword), error);
            return await ShowStepAsync(3, account.Id);
        }
        await api.LogAsync(account.Name, "Password reset");
        HttpContext.Session.Remove(VerifiedKey);
        return RedirectToPage("/Auth/Index", new { reason = "updated" });
    }

    private async Task<IActionResult> ShowStepAsync(int step, int accountId)
    {
        Step = step;
        AccountName = (await api.GetAsync(accountId))?.Name ?? "";
        DemoCode = step == 2 && _demoMode ? VerificationCode.DemoCode(HttpContext.Session) : null;
        return Page();
    }
}
