using System.Security.Claims;
using EMServices.Web.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace EMServices.Web.Services.Auth;

public static class UserExtensions
{
    public static int UserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Signs the account in with a cookie holding its id, name and role.
    public static Task SignInAccount(this HttpContext ctx, Account a)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, a.Id.ToString()),
            new(ClaimTypes.Name, a.Name),
            new(ClaimTypes.Role, a.Role),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return ctx.SignInAsync(new ClaimsPrincipal(identity));
    }

    // Where each role lands after signing in.
    public static string HomePage(string role) => role == Roles.Admin ? "/Admin/Index" : "/Today/Index";
}
