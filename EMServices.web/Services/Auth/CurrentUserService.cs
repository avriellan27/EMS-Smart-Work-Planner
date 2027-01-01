using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Stubs;

namespace EMServices.Web.Services.Auth;

// Real signed in user for the header. Program.cs loads the account from the API once per request
// (when it checks the sign in cookie) and keeps it in HttpContext.Items.
public sealed class CurrentUserService(IHttpContextAccessor http) : ICurrentUserService
{
    public const string ItemKey = "ems.currentAccount";

    public Account? Account => http.HttpContext?.Items[ItemKey] as Account;

    public string Name => Account?.Name ?? "";
    public string Role => Account is null ? "" : Roles.Display(Account.Role);
    public string BuddyName => Account?.BuddyName ?? "";
}
