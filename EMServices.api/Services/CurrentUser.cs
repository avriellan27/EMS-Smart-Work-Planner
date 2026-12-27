namespace EMServices.Api.Services;

public interface ICurrentUser
{
    string Name { get; }
    string Role { get; }
}
