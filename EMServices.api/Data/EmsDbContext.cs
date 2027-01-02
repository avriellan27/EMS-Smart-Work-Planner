using EMServices.Api.Models;
using EMServices.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EMServices.Api.Data;

// The group's shared database (SQLite file: EMServices.api/App_Data/ems.db).
// To add your table: add a DbSet here and your entity in Models/Entities,
// then delete App_Data/ems.db and run the API again so it is recreated.
public sealed class EmsDbContext(DbContextOptions<EmsDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();          // Faith
    public DbSet<ActivityEntry> ActivityLog => Set<ActivityEntry>(); // Faith
    public DbSet<OpsAlert> OpsAlerts => Set<OpsAlert>();
    // public DbSet<TaskItem> Tasks => Set<TaskItem>();        // Avriel

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Account>(e =>
        {
            e.Property(a => a.Name).HasMaxLength(100).UseCollation("NOCASE");
            e.HasIndex(a => a.Name).IsUnique();   // no two accounts with the same name
            e.Property(a => a.Role).HasMaxLength(20);
            e.Ignore(a => a.IsLocked);
        });
        model.Entity<ActivityEntry>(e =>
        {
            e.Property(a => a.UserName).HasMaxLength(100);
            e.Property(a => a.Action).HasMaxLength(300);
            e.HasIndex(a => a.At);
        });
        model.Entity<OpsAlert>(e =>
        {
            e.Property(alert => alert.Title).HasMaxLength(200).IsRequired();
            e.Property(alert => alert.Block).HasMaxLength(100).IsRequired();
            e.Property(alert => alert.Level).HasMaxLength(100).IsRequired();
            e.Property(alert => alert.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(alert => alert.RaisedBy).HasMaxLength(100).IsRequired();
            e.Property(alert => alert.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(alert => alert.RaisedAt);
        });
    }
}
