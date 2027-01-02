using EMServices.Api.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMServices.Api.Data;

// Sample accounts, created the first time the API runs. All passwords: demo123.
public static class DemoData
{
    public const string Password = "demo123";

    public static void EnsureReady(EmsDbContext db)
    {
        db.Database.EnsureCreated();
        if (!db.Accounts.Any()) SeedAccounts(db);
    }

    // "Reset demo data": puts the sample accounts back and clears the activity log.
    public static void ResetAccounts(EmsDbContext db)
    {
        db.ActivityLog.ExecuteDelete();
        db.Accounts.ExecuteDelete();
        SeedAccounts(db);
    }

    private static void SeedAccounts(EmsDbContext db)
    {
        var hasher = new PasswordHasher<Account>();
        Account Make(string name, string role)
        {
            var a = new Account { Name = name, Role = role };
            a.PasswordHash = hasher.HashPassword(a, Password);
            return a;
        }

        var ashton = Make("Ashton", Roles.Officer);
        var weile = Make("Weile", Roles.Officer);
        db.Accounts.AddRange(ashton, weile, Make("Joden", Roles.Supervisor), Make("Admin", Roles.Admin));
        db.SaveChanges();

        ashton.BuddyId = weile.Id;   // Ashton and Weile are buddies
        weile.BuddyId = ashton.Id;
        db.SaveChanges();
    }
}
