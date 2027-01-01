using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages;

public sealed class IndexModel : PageModel
{
    // Admin lands on Accounts, everyone else on Today.
    public IActionResult OnGet() =>
        RedirectToPage(UserExtensions.HomePage(User.IsInRole(Roles.Admin) ? Roles.Admin : Roles.Officer));
}
