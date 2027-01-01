using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Sign in step 2: the 6 digit code.
public sealed class VerifyModel(AccountStore store, IConfiguration config) : PageModel
{
    private readonly bool _demoMode = config.GetValue("DemoMode", true);

    [BindProperty] public string? Code { get; set; }
    public string Name { get; set; } = "";
    public string? DemoCode { get; set; }
    public string? Message { get; set; }

    private bool Load()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Login);
        var account = id is int i ? store.Get(i) : null;
        if (account is null) return false;
        Name = account.Name;
        DemoCode = _demoMode ? VerificationCode.DemoCode(HttpContext.Session) : null;
        return true;
    }

    public IActionResult OnGet() => Load() ? Page() : RedirectToPage("/Auth/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        var error = VerificationCode.Check(HttpContext.Session, VerificationCode.Login, Code, out var restart);
        if (restart) return RedirectToPage("/Auth/Index");
        if (error is not null)
        {
            Load();
            ModelState.AddModelError(nameof(Code), error);
            return Page();
        }

        var account = store.Get(VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Login)!.Value)!;
        VerificationCode.Clear(HttpContext.Session);
        await HttpContext.SignInAccount(account);
        store.Log(account.Name, "Signed in successfully");
        return RedirectToPage(UserExtensions.HomePage(account.Role));
    }

    public IActionResult OnPostResend()
    {
        var id = VerificationCode.PendingUser(HttpContext.Session, VerificationCode.Login);
        if (id is null) return RedirectToPage("/Auth/Index");
        VerificationCode.Start(HttpContext.Session, id.Value, VerificationCode.Login);
        Load();
        Message = "A new code has been sent.";
        return Page();
    }
}
