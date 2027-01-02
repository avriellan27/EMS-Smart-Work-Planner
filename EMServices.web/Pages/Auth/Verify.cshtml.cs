using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Sign in step 2: the 6 digit code.
public sealed class VerifyModel(AccountApiClient api, IConfiguration config) : PageModel
{
    private readonly bool _demoMode = config.GetValue("DemoMode", true);

    [BindProperty] public string? Code { get; set; }
    public string Name { get; set; } = "";
    public string? DemoCode { get; set; }
    public string? Message { get; set; }

    private async Task<Account?> LoadAsync()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Login);
        var account = id is int i ? await api.GetAsync(i) : null;
        if (account is null) return null;
        Name = account.Name;
        DemoCode = _demoMode ? VerificationCode.DemoCode(HttpContext.Session) : null;
        return account;
    }

    public async Task<IActionResult> OnGetAsync() => await LoadAsync() is null ? RedirectToPage("/Auth/Index") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        var error = VerificationCode.Check(HttpContext.Session, VerificationCode.Login, Code, out var restart);
        if (restart) return RedirectToPage("/Auth/Index");
        var account = await LoadAsync();
        if (account is null) return RedirectToPage("/Auth/Index");
        if (error is not null)
        {
            ModelState.AddModelError(nameof(Code), error);
            return Page();
        }

        VerificationCode.Clear(HttpContext.Session);
        await HttpContext.SignInAccount(account);
        await api.LogAsync(account.Name, "Signed in successfully");
        return RedirectToPage(UserExtensions.HomePage(account.Role));
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Login);
        if (id is null) return RedirectToPage("/Auth/Index");
        VerificationCode.Start(HttpContext.Session, id.Value, VerificationCode.Login);
        await LoadAsync();
        Message = "A new code has been sent.";
        return Page();
    }
}
