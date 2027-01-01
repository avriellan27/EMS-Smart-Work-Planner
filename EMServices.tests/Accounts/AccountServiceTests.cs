using EMServices.Api.Data;
using EMServices.Api.Models.Entities;
using EMServices.Api.Services.Accounts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EMServices.tests.Accounts;

// Runs against a real SQLite database kept in memory, so the rules are checked end to end.
public sealed class AccountServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly EmsDbContext _db;
    private readonly AccountService _accounts;

    public AccountServiceTests()
    {
        _connection.Open();
        _db = new EmsDbContext(new DbContextOptionsBuilder<EmsDbContext>().UseSqlite(_connection).Options);
        DemoData.EnsureReady(_db);
        _accounts = new AccountService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private int IdOf(string name) => _accounts.FindByName(name)!.Id;

    [Fact]
    public void Seed_creates_four_sample_accounts_with_ashton_and_weile_as_buddies()
    {
        var all = _accounts.All();
        Assert.Equal(["Admin", "Ashton", "Joden", "Weile"], all.Select(a => a.Name));
        Assert.Equal("Weile", _accounts.BuddyNameOf("Ashton"));
        Assert.Equal("Ashton", _accounts.BuddyNameOf("Weile"));
        Assert.Equal(Roles.Supervisor, _accounts.FindByName("Joden")!.Role);
        Assert.Equal(Roles.Admin, _accounts.FindByName("Admin")!.Role);
    }

    [Fact]
    public void Passwords_are_stored_hashed()
    {
        var stored = _db.Accounts.Single(a => a.Name == "Ashton").PasswordHash;
        Assert.NotEqual(DemoData.Password, stored);
        Assert.True(_accounts.CheckPassword(IdOf("Ashton"), DemoData.Password));
    }

    [Fact]
    public void Login_works_with_the_right_password_and_any_letter_case()
    {
        var result = _accounts.Login("ashton", DemoData.Password);
        Assert.Equal("Ok", result.Outcome);
        Assert.Equal("Ashton", result.Account!.Name);
    }

    [Fact]
    public void Unknown_name_is_reported()
    {
        Assert.Equal("NoAccount", _accounts.Login("Nobody", "x").Outcome);
    }

    [Fact]
    public void Third_wrong_password_locks_the_account_even_for_the_right_password()
    {
        Assert.Equal(2, _accounts.Login("Ashton", "bad").TriesLeft);
        Assert.Equal(1, _accounts.Login("Ashton", "bad").TriesLeft);
        var third = _accounts.Login("Ashton", "bad");
        Assert.Equal("Locked", third.Outcome);
        Assert.Equal(AccountService.LockSeconds, third.SecondsLeft);

        Assert.Equal("Locked", _accounts.Login("Ashton", DemoData.Password).Outcome);
        Assert.Contains(_accounts.Activity("locked"), e => e.UserName == "Ashton");
    }

    [Fact]
    public void Unlock_lets_a_locked_account_sign_in_again()
    {
        for (var i = 0; i < 3; i++) _accounts.Login("Ashton", "bad");
        Assert.Null(_accounts.Unlock(IdOf("Ashton")));
        Assert.Equal("Ok", _accounts.Login("Ashton", DemoData.Password).Outcome);
    }

    [Fact]
    public void New_accounts_are_always_officers_and_names_are_unique()
    {
        var (created, error) = _accounts.Create("Priya", "12345");
        Assert.Null(error);
        Assert.Equal(Roles.Officer, created!.Role);

        Assert.NotNull(_accounts.Create("PRIYA", "12345").Error);   // same name, different case
        Assert.NotNull(_accounts.Create("Sam", "123").Error);       // too short
    }

    [Fact]
    public void Pairing_buddies_breaks_the_old_pairs()
    {
        var (priya, _) = _accounts.Create("Priya", "12345");
        Assert.Null(_accounts.PairBuddies(priya!.Id, IdOf("Ashton")));

        Assert.Equal("Ashton", _accounts.BuddyNameOf("Priya"));
        Assert.Equal("Priya", _accounts.BuddyNameOf("Ashton"));
        Assert.Null(_accounts.BuddyNameOf("Weile"));                // lost Ashton
    }

    [Fact]
    public void Only_officers_can_be_buddies_or_deleted()
    {
        Assert.NotNull(_accounts.PairBuddies(IdOf("Ashton"), IdOf("Joden")));
        Assert.NotNull(_accounts.Delete(IdOf("Joden")));
    }

    [Fact]
    public void Deleting_an_officer_unassigns_their_buddy()
    {
        Assert.Null(_accounts.Delete(IdOf("Weile")));
        Assert.Null(_accounts.FindByName("Weile"));
        Assert.Null(_accounts.BuddyNameOf("Ashton"));
    }

    [Fact]
    public void Changing_an_officer_to_supervisor_removes_their_buddy_pair()
    {
        Assert.Null(_accounts.Update(IdOf("Ashton"), "Ashton", Roles.Supervisor));
        Assert.Equal(Roles.Supervisor, _accounts.FindByName("Ashton")!.Role);
        Assert.Null(_accounts.BuddyNameOf("Weile"));
    }

    [Fact]
    public void Reset_password_gives_a_working_temporary_password()
    {
        Assert.Null(_accounts.ResetPassword(IdOf("Joden"), out var temp));
        Assert.Equal("Ok", _accounts.Login("Joden", temp).Outcome);
        Assert.NotEqual("Ok", _accounts.Login("Joden", DemoData.Password).Outcome);
    }

    [Fact]
    public void Activity_log_search_matches_person_or_action()
    {
        _accounts.Log("Joden", "Assigned buddy: Priya and Ashton");
        _accounts.Log("Weile", "Signed in successfully");
        Assert.Single(_accounts.Activity("buddy"));
        Assert.Single(_accounts.Activity("weile"));
        Assert.Equal(2, _accounts.Activity(null).Count);
    }

    [Fact]
    public void Reset_demo_puts_the_sample_accounts_back()
    {
        _accounts.Create("Priya", "12345");
        _accounts.Log("Joden", "Something");
        _accounts.ResetDemo();
        Assert.Equal(4, _accounts.All().Count);
        Assert.Empty(_accounts.Activity(null));
    }
}
