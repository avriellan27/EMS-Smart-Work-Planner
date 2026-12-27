namespace EMServices.Api.Services;

// Replaced by the group's authenticated user and role model.
public sealed class SampleCurrentUser : ICurrentUser
{
    public string Name => "Ashton";
    public string Role => "Supervisor";
}
