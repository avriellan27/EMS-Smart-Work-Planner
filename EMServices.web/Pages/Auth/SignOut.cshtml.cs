using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Logout button, Sign out on My Account, and the idle timer all post here.
// No antiforgery check: the idle timer may post after the sign in cookie has already expired.
[IgnoreAntiforgeryToken]
public sealed class SignOutModel(AccountApiClient api) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync(string? reason)
    {
        var idle = reason == "idle";
        if (User.Identity?.IsAuthenticated == true)
        {
            try { await api.LogAsync(User.Identity.Name!, idle ? "Signed out after 5 minutes idle" : "Signed out"); }
            catch (HttpRequestException) { /* still sign out if the API is down */ }
        }
        await HttpContext.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToPage("/Auth/Index", new { reason = idle ? "idle" : "signedout" });
    }
}
