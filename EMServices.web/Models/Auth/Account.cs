namespace EMServices.Web.Models.Auth;

// An account as the API sends it (EMServices.api/Dtos/Accounts). No password hash.
public sealed class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = Roles.Officer;
    public int? BuddyId { get; set; }
    public string? BuddyName { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Result of POST api/accounts/login. Outcome: Ok, NoAccount, WrongPassword or Locked.
public sealed class LoginResult
{
    public string Outcome { get; set; } = "";
    public Account? Account { get; set; }
    public int TriesLeft { get; set; }
    public int SecondsLeft { get; set; }
}

// The roles. To add one later (e.g. Manager): add it here and in EMServices.api/Models/Entities/Account.cs,
// give it a policy in Program.cs, and list it on the menu items it should see in Navigation/NavMenu.cs.
public static class Roles
{
    public const string Officer = "Officer";
    public const string Supervisor = "Supervisor";
    public const string Admin = "Admin";

    public static readonly string[] All = [Officer, Supervisor, Admin];

    public static string Display(string role) => role == Officer ? "Estate Officer" : role;
}
