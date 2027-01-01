using System.ComponentModel.DataAnnotations;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Sign in step 1: name and password, with lockout after 3 wrong passwords.
public sealed class IndexModel(AccountStore store) : PageModel
{
    public const int MaxTries = 3;      // wrong passwords before lockout
    public const int LockSeconds = 60;  // how long the account stays locked

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter your name.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? Reason { get; set; } // message from another page
    public int LockedSecondsLeft { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? Redirect("/") : Page();

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid) return Page();

        var account = store.Find(Input.Name);
        if (account is null)
        {
            ModelState.AddModelError("Input.Name", "No account found with that name.");
            return Page();
        }

        if (account.IsLocked)
        {
            LockedSecondsLeft = (int)Math.Ceiling((account.LockedUntil!.Value - DateTime.UtcNow).TotalSeconds);
            return Page();
        }

        if (!store.CheckPassword(account, Input.Password))
        {
            var tries = account.FailedAttempts + 1;
            if (tries >= MaxTries)
            {
                store.Update(account, a => { a.FailedAttempts = 0; a.LockedUntil = DateTime.UtcNow.AddSeconds(LockSeconds); });
                store.Log(account.Name, $"Account locked after {MaxTries} wrong passwords");
                LockedSecondsLeft = LockSeconds;
                return Page();
            }
            store.Update(account, a => a.FailedAttempts = tries);
            var left = MaxTries - tries;
            ModelState.AddModelError("Input.Password", $"Wrong password. {left} {(left == 1 ? "try" : "tries")} left.");
            return Page();
        }

        store.Update(account, a => { a.FailedAttempts = 0; a.LockedUntil = null; });
        VerificationCode.Start(HttpContext.Session, account.Id, VerificationCode.Login);
        return RedirectToPage("/Auth/Verify");
    }

    // Demo only: "Reset demo data" button
    public IActionResult OnPostResetDemo()
    {
        store.Reset();
        HttpContext.Session.Clear();
        return RedirectToPage();
    }
}
