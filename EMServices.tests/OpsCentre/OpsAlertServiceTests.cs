using EMServices.Api.Data;
using EMServices.Api.Dtos;
using EMServices.Api.Models;
using EMServices.Api.Models.Entities;
using EMServices.Api.Services;
using EMServices.Api.Services.Accounts;
using EMServices.Api.Services.Today;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EMServices.tests.OpsCentre;

public sealed class OpsAlertServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 27);
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 4, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Convert_CreatesOneTaskWithSafetyCategory()
    {
        var (service, store, creator) = CreateService();
        var alert = store.Find(1)!;

        var result = await service.ConvertAsync(alert.Id, Request(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(result.Value!.IsConverted);
        var createdTask = Assert.Single(creator.GetCreatedTasks());
        Assert.Equal(TaskCategory.Safety, createdTask.Category);
        Assert.Equal(createdTask.Id, store.Find(alert.Id)!.TaskId);
    }

    [Theory]
    [InlineData(true, OpsAlertPriority.Critical, TaskCategory.Safety, TaskPriority.High)]
    [InlineData(false, OpsAlertPriority.Critical, TaskCategory.ResidentUrgent, TaskPriority.High)]
    [InlineData(false, OpsAlertPriority.High, TaskCategory.ResidentUrgent, TaskPriority.High)]
    [InlineData(false, OpsAlertPriority.Medium, TaskCategory.Maintenance, TaskPriority.Medium)]
    [InlineData(false, OpsAlertPriority.Low, TaskCategory.Maintenance, TaskPriority.Low)]
    public async Task Convert_MapsAlertToTaskCategoryAndPriority(
        bool isSafety,
        OpsAlertPriority alertPriority,
        TaskCategory expectedCategory,
        TaskPriority expectedPriority)
    {
        var (service, store, creator) = CreateService();
        var alert = store.Find(2)! with { IsSafety = isSafety, Priority = alertPriority };
        store.Replace(alert);

        var result = await service.ConvertAsync(alert.Id, Request(), CancellationToken.None);

        Assert.True(result.Succeeded);
        var createdTask = Assert.Single(creator.GetCreatedTasks());
        Assert.Equal(expectedCategory, createdTask.Category);
        Assert.Equal(expectedPriority, createdTask.Priority);
    }

    [Fact]
    public async Task Convert_SecondAttemptReturnsConflict()
    {
        var (service, store, creator) = CreateService();
        var alert = store.Find(1)!;

        await service.ConvertAsync(alert.Id, Request(), CancellationToken.None);
        var second = await service.ConvertAsync(alert.Id, Request(), CancellationToken.None);

        Assert.Equal(409, second.StatusCode);
        Assert.Single(creator.GetCreatedTasks());
    }

    [Fact]
    public void DismissAndUndoDismiss_RestoresNewAlert()
    {
        var (service, store, _) = CreateService();
        var alert = store.Find(2)!;

        var dismissed = service.Dismiss(alert.Id);
        var restored = service.UndoDismiss(alert.Id);

        Assert.Equal(OpsAlertStatus.Dismissed.ToString(), dismissed.Value!.Status);
        Assert.NotNull(dismissed.Value.DismissedAt);
        Assert.Equal(OpsAlertStatus.New.ToString(), restored.Value!.Status);
        Assert.Null(restored.Value.DismissedAt);
    }

    [Fact]
    public async Task GetAlerts_OrdersSafetyFirstThenPriorityThenNewest()
    {
        var (service, _, _) = CreateService();

        var result = await service.GetAlertsAsync(0, 20);

        Assert.True(result.Succeeded);
        Assert.Equal([1, 3, 2, 4, 5, 6], result.Value!.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task GetAlerts_IncludesRecentConvertedAfterNewAndExcludesOlderConverted()
    {
        var (service, store, _) = CreateService();
        store.Replace(store.Find(1)! with
        {
            Status = OpsAlertStatus.Converted,
            TaskId = 101,
            RaisedAt = Now.AddHours(-23)
        });
        store.Replace(store.Find(2)! with { Status = OpsAlertStatus.Dismissed });
        store.Add(new OpsAlert(
            0,
            "Older converted alert",
            "Blk 210",
            "Level 1",
            OpsAlertPriority.Critical,
            true,
            "Hafiz",
            Now.AddHours(-25),
            OpsAlertStatus.Converted,
            102));
        store.Add(new OpsAlert(
            0,
            "Boundary converted alert",
            "Blk 211",
            "Level 1",
            OpsAlertPriority.Low,
            false,
            "Wei Ling",
            Now.AddHours(-24),
            OpsAlertStatus.Converted,
            103));

        var result = await service.GetAlertsAsync(0, 20);

        Assert.True(result.Succeeded);
        Assert.Equal([3, 4, 5, 6, 1, 8], result.Value!.Items.Select(item => item.Id));
        Assert.Equal([101, 103], result.Value.Items
            .Where(item => item.Status == OpsAlertStatus.Converted.ToString())
            .Select(item => item.TaskId));
    }

    [Fact]
    public async Task GetAlerts_FlagsDuplicateWithinTwentyFourHours()
    {
        var (service, store, _) = CreateService();
        var duplicate = store.Add(new OpsAlert(0, "Fire door closer failed", "Blk 203 Level 5", "Fire safety", OpsAlertPriority.High, true, "Hafiz", Now.AddHours(-2)));

        var result = await service.GetAlertsAsync(0, 20);

        Assert.True(result.Value!.Items.Single(item => item.Id == duplicate.Id).IsPossibleDuplicate);
        Assert.Equal(7, result.Value.Items.Count);
    }

    [Fact]
    public async Task GetAlerts_EmptyStoreReturnsEmptyList()
    {
        var (service, _, _) = CreateService(store: new EmptyOpsAlertStore());

        var result = await service.GetAlertsAsync(0, 20);

        Assert.Empty(result.Value!.Items);
        Assert.False(result.Value.HasMore);
    }

    [Fact]
    public async Task OfficerBoard_LoadTodayHoursFromSourceTasks()
    {
        var tasks = new[]
        {
            MakeTask(10, 2, Today),
            MakeTask(11, 1.5, Today.AddDays(-1)),
            MakeTask(12, 6, Today.AddDays(1)),
            MakeTask(13, 4, Today, PlanTaskStatus.Completed)
        };
        var (service, _, _) = CreateService(source: new FakeTodayTaskSource(tasks));

        var board = await service.GetOfficerBoardAsync();

        var ashton = board.Single(item => item.Name == "Ashton");
        Assert.Equal(3.5, ashton.LoadTodayHours);
        Assert.Equal(8, ashton.CapacityHours);
    }

    [Fact]
    public void EfOpsAlertStore_SeedsSixAlertsAndPersistsStateChanges()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<EmsDbContext>().UseSqlite(connection).Options;
        var timeProvider = new FakeTimeProvider(Now);
        using (var db = new EmsDbContext(options))
        {
            db.Database.EnsureCreated();
            var store = new EfOpsAlertStore(db, timeProvider);
            var seeded = store.GetAll();
            Assert.Equal(6, seeded.Count);
            Assert.Equal(2, seeded.Count(alert => alert.IsSafety));

            var alert = store.Find(seeded[0].Id)!;
            store.Replace(alert with { Status = OpsAlertStatus.Dismissed, DismissedAt = Now });
        }

        using var verificationDb = new EmsDbContext(options);
        var persisted = verificationDb.OpsAlerts.Single(alert => alert.Id == 1);
        Assert.Equal(OpsAlertStatus.Dismissed, persisted.Status);
        Assert.Equal(Now, persisted.DismissedAt);
    }

    [Fact]
    public async Task OfficerBoard_UsesOnlyOfficerAccounts()
    {
        var (service, _, _) = CreateService();

        var board = await service.GetOfficerBoardAsync();

        Assert.Equal(["Ashton", "Mei Ling", "Weile"], board.Select(officer => officer.Name).OrderBy(name => name));
        Assert.DoesNotContain(board, officer => officer.Name == "Raj Supervisor");
    }

    [Fact]
    public async Task Convert_AssigningToOfficerOnLeaveReturnsWarningUntilConfirmed()
    {
        var (service, store, creator) = CreateService();
        var request = Request() with { AssigneeId = "Mei Ling" };

        var result = await service.ConvertAsync(store.Find(1)!.Id, request, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(result.Value!.IsConverted);
        Assert.Contains("on leave", result.Value.Warning, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(creator.GetCreatedTasks());
    }

    private static (OpsAlertService Service, IOpsAlertStore Store, SampleTaskCreator Creator) CreateService(
        ITodaySampleTaskSource? source = null,
        IOpsAlertStore? store = null)
    {
        var timeProvider = new FakeTimeProvider(Now);
        var alertStore = store ?? new InMemoryOpsAlertStore(timeProvider);
        var taskCreator = new SampleTaskCreator();
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var db = new EmsDbContext(new DbContextOptionsBuilder<EmsDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.Accounts.AddRange(
            new Account { Name = "Ashton", Role = Roles.Officer },
            new Account { Name = "Weile", Role = Roles.Officer },
            new Account { Name = "Mei Ling", Role = Roles.Officer },
            new Account { Name = "Raj Supervisor", Role = Roles.Supervisor });
        db.SaveChanges();
        var directory = new SampleOfficerDirectory(new AccountService(db));
        var service = new OpsAlertService(
            alertStore,
            source ?? new FakeTodayTaskSource([]),
            taskCreator,
            directory,
            new SampleCurrentUser(),
            new NoOpActivityLogger(),
            timeProvider);
        return (service, alertStore, taskCreator);
    }

    private static ConvertAlertRequest Request() => new()
    {
        DueDate = Today,
        EffortHours = 1
    };

    private static PlanTask MakeTask(int id, double hours, DateOnly scheduledDate, PlanTaskStatus status = PlanTaskStatus.Open) =>
        new(id, $"Task {id}", "Blk 100", TaskCategory.Maintenance, TaskPriority.Medium, Today, scheduledDate, hours, status);

    private sealed class FakeTodayTaskSource(IReadOnlyList<PlanTask> tasks) : ITodaySampleTaskSource
    {
        public Task<IReadOnlyList<PlanTask>> GetTasksAsync(DateOnly today, CancellationToken cancellationToken = default) =>
            Task.FromResult(tasks);
    }

    private sealed class EmptyOpsAlertStore : IOpsAlertStore
    {
        public IReadOnlyList<OpsAlert> GetAll() => [];
        public OpsAlert? Find(int id) => null;
        public OpsAlert Add(OpsAlert alert) => throw new NotSupportedException();
        public void Replace(OpsAlert alert) => throw new NotSupportedException();
    }

    private sealed class NoOpActivityLogger : IActivityLogger
    {
        public void Write(string actor, string action, int alertId, int? taskId = null)
        {
        }
    }

    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
