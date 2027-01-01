using System.Text.Json;
using EMServices.Web.Models.ActivityLog;
using EMServices.Web.Models.Auth;
using Microsoft.AspNetCore.Identity;

namespace EMServices.Web.Services.Auth;

// Keeps all accounts and the activity log.
// Prototype: saved in EMServices.web/App_Data/accounts.json.
// When the group's database is ready (EMServices.api/Data), only this class needs to change.
public sealed class AccountStore
{
    public const string DemoPassword = "demo123";

    private readonly string _file;
    private readonly object _lock = new();
    private readonly PasswordHasher<Account> _hasher = new();
    private Data _data = new();

    private sealed class Data
    {
        public List<Account> Accounts { get; set; } = [];
        public List<ActivityEntry> Activity { get; set; } = [];
    }

    public AccountStore(IWebHostEnvironment env)
    {
        var folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "accounts.json");

        if (File.Exists(_file))
            _data = JsonSerializer.Deserialize<Data>(File.ReadAllText(_file)) ?? new Data();
        if (_data.Accounts.Count == 0) Seed();
    }

    // ---------- Reading ----------
    public List<Account> All() { lock (_lock) return _data.Accounts.OrderBy(a => a.Name).ToList(); }

    public Account? Get(int id) { lock (_lock) return _data.Accounts.FirstOrDefault(a => a.Id == id); }

    public Account? Find(string name)
    {
        lock (_lock)
            return _data.Accounts.FirstOrDefault(a =>
                string.Equals(a.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public string? BuddyName(Account a) => a.BuddyId is int id ? Get(id)?.Name : null;

    public List<ActivityEntry> Activity(string? search)
    {
        lock (_lock)
        {
            var q = _data.Activity.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(e => e.Action.Contains(search, StringComparison.OrdinalIgnoreCase)
                              || e.UserName.Contains(search, StringComparison.OrdinalIgnoreCase));
            return q.OrderByDescending(e => e.Id).Take(200).ToList();
        }
    }

    // ---------- Passwords (hashed, never stored as plain text) ----------
    public bool CheckPassword(Account a, string password) =>
        _hasher.VerifyHashedPassword(a, a.PasswordHash, password) != PasswordVerificationResult.Failed;

    public void SetPassword(Account a, string password)
    {
        lock (_lock) { a.PasswordHash = _hasher.HashPassword(a, password); Save(); }
    }

    // ---------- Writing ----------
    public void Update(Account a, Action<Account> change)
    {
        lock (_lock) { change(a); Save(); }
    }

    public Account Create(string name, string password, string role = Roles.Officer)
    {
        lock (_lock)
        {
            var a = new Account
            {
                Id = _data.Accounts.Count == 0 ? 1 : _data.Accounts.Max(x => x.Id) + 1,
                Name = name.Trim(),
                Role = role,
            };
            a.PasswordHash = _hasher.HashPassword(a, password);
            _data.Accounts.Add(a);
            Save();
            return a;
        }
    }

    // Pairs two officers as buddies. Their old buddies become unassigned.
    public void PairBuddies(Account a, Account b)
    {
        lock (_lock)
        {
            ClearBuddy(a);
            ClearBuddy(b);
            a.BuddyId = b.Id;
            b.BuddyId = a.Id;
            Save();
        }
    }

    public void ClearBuddy(Account a)
    {
        lock (_lock)
        {
            if (a.BuddyId is int id && Get(id) is Account old && old.BuddyId == a.Id) old.BuddyId = null;
            a.BuddyId = null;
            Save();
        }
    }

    public void Delete(Account a)
    {
        lock (_lock)
        {
            ClearBuddy(a);
            _data.Accounts.Remove(a);
            Save();
        }
    }

    public void Log(string userName, string action)
    {
        lock (_lock)
        {
            _data.Activity.Add(new ActivityEntry
            {
                Id = _data.Activity.Count == 0 ? 1 : _data.Activity.Max(e => e.Id) + 1,
                UserName = userName,
                Action = action,
            });
            Save();
        }
    }

    // ---------- Demo data ----------
    public void Reset()
    {
        lock (_lock) { _data = new Data(); Seed(); }
    }

    private void Seed()
    {
        var ashton = Create("Ashton", DemoPassword);
        var weile = Create("Weile", DemoPassword);
        Create("Joden", DemoPassword, Roles.Supervisor);
        Create("Admin", DemoPassword, Roles.Admin);
        PairBuddies(ashton, weile);
    }

    private void Save() =>
        File.WriteAllText(_file, JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true }));
}
