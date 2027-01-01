using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Logout button, Sign out on My Account, and the idle timer all post here.
// No antiforgery check: the idle timer may post after the sign in cookie has already expired.
[IgnoreAntiforgeryToken]
public sealed class SignOutModel(AccountStore store) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync(string? reason)
    {
        var idle = reason == "idle";
        if (User.Identity?.IsAuthenticated == true)
            store.Log(User.Identity.Name!, idle ? "Signed out after 5 minutes idle" : "Signed out");
        await HttpContext.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToPage("/Auth/Index", new { reason = idle ? "idle" : "signedout" });
    }
}
