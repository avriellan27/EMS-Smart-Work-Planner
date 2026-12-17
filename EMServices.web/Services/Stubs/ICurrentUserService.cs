namespace EMServices.Web.Services.Stubs;

public interface ICurrentUserService
{
    string Name { get; }
    string Role { get; }
    string BuddyName { get; }
}
