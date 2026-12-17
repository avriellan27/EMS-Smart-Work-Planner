namespace EMServices.Web.Services.Stubs;

// TODO(Faith): replace with real login
public sealed class StubCurrentUserService : ICurrentUserService
{
    public string Name => "Ashton";
    public string Role => "Estate Officer";
    public string BuddyName => "Weile";
}
