using System.ComponentModel.DataAnnotations;
using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Sign in step 1: name and password. The API checks the password and handles lockout.
public sealed class IndexModel(AccountApiClient api) : PageModel
{
    public const int MaxTries = 3;      // shown on the page; the rule itself is in EMServices.api AccountService
    public const int LockSeconds = 60;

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
    public string? ServerError { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? Redirect("/") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        LoginResult result;
        try { result = await api.LoginAsync(Input.Name, Input.Password); }
        catch (HttpRequestException) { ServerError = ApiDown; return Page(); }

        switch (result.Outcome)
        {
            case "NoAccount":
                ModelState.AddModelError("Input.Name", "No account found with that name.");
                return Page();
            case "WrongPassword":
                ModelState.AddModelError("Input.Password",
                    $"Wrong password. {result.TriesLeft} {(result.TriesLeft == 1 ? "try" : "tries")} left.");
                return Page();
            case "Locked":
                LockedSecondsLeft = result.SecondsLeft;
                return Page();
        }

        VerificationCode.Start(HttpContext.Session, result.Account!.Id, VerificationCode.Login);
        return RedirectToPage("/Auth/Verify");
    }

    // Demo only: "Reset demo data" button
    public async Task<IActionResult> OnPostResetDemoAsync()
    {
        try { await api.ResetDemoAsync(); }
        catch (HttpRequestException) { ServerError = ApiDown; return Page(); }
        HttpContext.Session.Clear();
        return RedirectToPage();
    }

    public const string ApiDown = "Can't reach the server. Make sure EMServices.api is running (dotnet run in EMServices.api).";
}
