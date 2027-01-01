using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Stubs;

namespace EMServices.Web.Services.Auth;

// Real signed in user. Replaces StubCurrentUserService, so the header shows whoever is signed in.
public sealed class CurrentUserService(IHttpContextAccessor http, AccountStore store) : ICurrentUserService
{
    private Account? Me
    {
        get
        {
            var user = http.HttpContext?.User;
            return user?.Identity?.IsAuthenticated == true ? store.Get(user.UserId()) : null;
        }
    }

    public string Name => Me?.Name ?? "";
    public string Role => Me is null ? "" : Roles.Display(Me.Role);
    public string BuddyName => Me is null ? "" : store.BuddyName(Me) ?? "";
}
