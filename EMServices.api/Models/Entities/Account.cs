namespace EMServices.Api.Models.Entities;

// Table: Accounts. One row per user. (Faith)
public sealed class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // hashed, never plain text
    public string Role { get; set; } = Roles.Officer;
    public int? BuddyId { get; set; }                 // the paired officer's Id
    public int FailedAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }        // UTC
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsLocked => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;
}

public static class Roles
{
    public const string Officer = "Officer";
    public const string Supervisor = "Supervisor";
    public const string Admin = "Admin";

    public static readonly string[] All = [Officer, Supervisor, Admin];
}
