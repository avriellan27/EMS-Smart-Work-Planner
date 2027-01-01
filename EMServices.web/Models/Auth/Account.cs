namespace EMServices.Web.Models.Auth;

// One user account. Saved in App_Data/accounts.json for the prototype.
public sealed class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Officer;
    public int? BuddyId { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsLocked => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;
}

// The roles. To add one later (e.g. Manager): add it here, give it a policy in Program.cs,
// and list it on the menu items it should see in Navigation/NavMenu.cs.
public static class Roles
{
    public const string Officer = "Officer";
    public const string Supervisor = "Supervisor";
    public const string Admin = "Admin";

    public static readonly string[] All = [Officer, Supervisor, Admin];

    public static string Display(string role) => role == Officer ? "Estate Officer" : role;
}
