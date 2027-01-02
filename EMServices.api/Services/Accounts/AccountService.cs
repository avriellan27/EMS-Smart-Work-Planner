using System.Security.Cryptography;
using EMServices.Api.Data;
using EMServices.Api.Dtos.Accounts;
using EMServices.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMServices.Api.Services.Accounts;

// Accounts, buddy pairs and the activity log, stored in the shared database. (Faith)
// Teammates: inject AccountService to look up an officer or their buddy, or to write to the Activity Log.
public sealed class AccountService(EmsDbContext db)
{
    public const int MaxTries = 3;      // wrong passwords before lockout
    public const int LockSeconds = 60;  // how long the account stays locked
    public const int MinPassword = 5;

    private static readonly PasswordHasher<Account> Hasher = new();

    // ---------- Sign in ----------
    public LoginResponse Login(string name, string password)
    {
        var a = FindEntity(name);
        if (a is null) return new("NoAccount", null, 0, 0);

        var now = DateTime.UtcNow;
        if (a.IsLocked)
            return new("Locked", null, 0, (int)Math.Ceiling((a.LockedUntil!.Value - now).TotalSeconds));

        if (Hasher.VerifyHashedPassword(a, a.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            a.FailedAttempts += 1;
            if (a.FailedAttempts >= MaxTries)
            {
                a.FailedAttempts = 0;
                a.LockedUntil = now.AddSeconds(LockSeconds);
                Log(a.Name, $"Account locked after {MaxTries} wrong passwords");
                db.SaveChanges();
                return new("Locked", null, 0, LockSeconds);
            }
            db.SaveChanges();
            return new("WrongPassword", null, MaxTries - a.FailedAttempts, 0);
        }

        a.FailedAttempts = 0;
        a.LockedUntil = null;
        db.SaveChanges();
        return new("Ok", ToDto(a), 0, 0);
    }

    // ---------- Reading ----------
    public AccountDto? Get(int id) => db.Accounts.AsNoTracking().FirstOrDefault(a => a.Id == id) is Account a ? ToDto(a) : null;

    public AccountDto? FindByName(string name) => FindEntity(name) is Account a ? ToDto(a) : null;

    public List<AccountDto> All() => db.Accounts.AsNoTracking().OrderBy(a => a.Name).AsEnumerable().Select(ToDto).ToList();

    // For teammates: the buddy of an officer, by name. Null if none.
    public string? BuddyNameOf(string officerName) => FindByName(officerName)?.BuddyName;

    // For teammates: every officer's name.
    public List<string> OfficerNames() =>
        db.Accounts.AsNoTracking().Where(a => a.Role == Roles.Officer).OrderBy(a => a.Name).Select(a => a.Name).ToList();

    public bool CheckPassword(int id, string password) =>
        db.Accounts.Find(id) is Account a && Hasher.VerifyHashedPassword(a, a.PasswordHash, password) != PasswordVerificationResult.Failed;

    // ---------- Writing. Each returns an error message, or null if it worked. ----------
    public (AccountDto? Account, string? Error) Create(string name, string password)
    {
        name = (name ?? "").Trim();
        if (name.Length < 2) return (null, "Enter your full name.");
        if ((password ?? "").Length < MinPassword) return (null, $"Use at least {MinPassword} characters.");
        if (FindEntity(name) is not null) return (null, "An account with this name already exists.");

        var a = new Account { Name = name, Role = Roles.Officer }; // always an Estate Officer
        a.PasswordHash = Hasher.HashPassword(a, password!);
        db.Accounts.Add(a);
        db.SaveChanges();
        return (ToDto(a), null);
    }

    public string? SetPassword(int id, string password)
    {
        if ((password ?? "").Length < MinPassword) return $"Use at least {MinPassword} characters.";
        if (db.Accounts.Find(id) is not Account a) return "Account not found.";
        a.PasswordHash = Hasher.HashPassword(a, password!);
        a.FailedAttempts = 0;
        a.LockedUntil = null; // a new password also unlocks
        db.SaveChanges();
        return null;
    }

    public string? Unlock(int id)
    {
        if (db.Accounts.Find(id) is not Account a) return "Account not found.";
        a.FailedAttempts = 0;
        a.LockedUntil = null;
        db.SaveChanges();
        return null;
    }

    public string? ResetPassword(int id, out string tempPassword)
    {
        tempPassword = "ems" + RandomNumberGenerator.GetInt32(10000, 100000);
        return SetPassword(id, tempPassword);
    }

    public string? Update(int id, string name, string role)
    {
        if (db.Accounts.Find(id) is not Account a) return "Account not found.";
        name = (name ?? "").Trim();
        if (name.Length < 2) return "Enter a name of at least 2 characters.";
        if (FindEntity(name) is Account other && other.Id != id) return "Another account already uses this name.";
        if (!Roles.All.Contains(role)) return "Choose a role.";

        if (a.Role == Roles.Officer && role != Roles.Officer) ClearBuddy(a); // only officers have buddies
        a.Name = name;
        a.Role = role;
        db.SaveChanges();
        return null;
    }

    // Pairs two officers as buddies. Their old buddies become unassigned.
    public string? PairBuddies(int id, int buddyId)
    {
        var a = db.Accounts.Find(id);
        var b = db.Accounts.Find(buddyId);
        if (a is null || b is null || a.Id == b.Id) return "Choose an officer.";
        if (a.Role != Roles.Officer || b.Role != Roles.Officer) return "Only officers can be buddies.";

        ClearBuddy(a);
        ClearBuddy(b);
        a.BuddyId = b.Id;
        b.BuddyId = a.Id;
        db.SaveChanges();
        return null;
    }

    public string? Delete(int id)
    {
        if (db.Accounts.Find(id) is not Account a) return "Account not found.";
        if (a.Role != Roles.Officer) return "Only officer accounts can be deleted.";
        ClearBuddy(a);
        db.Accounts.Remove(a);
        db.SaveChanges();
        return null;
    }

    // ---------- Activity log ----------
    public void Log(string userName, string action)
    {
        db.ActivityLog.Add(new ActivityEntry { UserName = userName, Action = action });
        db.SaveChanges();
    }

    public List<ActivityDto> Activity(string? search)
    {
        var q = db.ActivityLog.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => EF.Functions.Like(e.Action, $"%{search}%") || EF.Functions.Like(e.UserName, $"%{search}%"));
        return q.OrderByDescending(e => e.Id).Take(200)
            .Select(e => new ActivityDto(e.Id, e.UserName, e.Action, e.At)).ToList();
    }

    public void ResetDemo() => DemoData.ResetAccounts(db);

    // ---------- Helpers ----------
    private Account? FindEntity(string name) =>
        db.Accounts.FirstOrDefault(a => a.Name == (name ?? "").Trim()); // NOCASE column: not case sensitive

    private void ClearBuddy(Account a)
    {
        if (a.BuddyId is int id && db.Accounts.Find(id) is Account old && old.BuddyId == a.Id) old.BuddyId = null;
        a.BuddyId = null;
    }

    private AccountDto ToDto(Account a)
    {
        var buddy = a.BuddyId is int id ? db.Accounts.AsNoTracking().Where(x => x.Id == id).Select(x => x.Name).FirstOrDefault() : null;
        return new(a.Id, a.Name, a.Role, a.BuddyId, buddy, a.FailedAttempts, a.LockedUntil, a.IsLocked, a.CreatedAt);
    }
}
