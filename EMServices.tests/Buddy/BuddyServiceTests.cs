using EMServices.Api.Services.Buddy;
using EMServices.Api.Services.Today;

namespace EMServices.tests.Buddy;

public sealed class BuddyServiceTests
{
    private static readonly DateOnly Today = new(2027, 1, 2);

    // Ashton gets task ids 1 and 2, Weile gets 3 and 4
    private static BuddyService NewService(MovingClock? clock = null)
    {
        var service = new BuddyService(clock ?? new MovingClock());
        PlanTask[] plan =
        [
            Plan(1, TaskCategory.ResidentUrgent),
            Plan(2, TaskCategory.Safety),
            Plan(3, TaskCategory.Maintenance, daysAhead: 1)
        ];
        service.AddTodayPlan("Ashton", plan);
        service.AddTodayPlan("Weile", plan);
        return service;
    }

    [Fact]
    public void AddTodayPlan_ShowsOnlyTodaysTasksSafetyFirst()
    {
        var tasks = NewService().GetBoard("Ashton", "Weile").MyTasks;

        Assert.Equal(2, tasks.Count);
        Assert.Equal("Task 2", tasks[0].Title);
    }

    [Fact]
    public void SendTask_WaitsForBuddy()
    {
        var service = NewService();

        Assert.Null(service.SendTask("Ashton", "Weile", 1, "Please help"));

        Assert.Single(service.GetBoard("Ashton", "Weile").Outgoing);
        Assert.Single(service.GetBoard("Weile", "Ashton").Incoming);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(3)]
    [InlineData(999)]
    public void SendTask_RejectsMissingOrOtherPeoplesTask(int? taskId)
    {
        var service = NewService();

        Assert.NotNull(service.SendTask("Ashton", "Weile", taskId, null));
        Assert.Empty(service.GetBoard("Ashton", "Weile").Outgoing);
    }

    [Fact]
    public void SendTask_RejectsLongNote()
    {
        Assert.NotNull(NewService().SendTask("Ashton", "Weile", 1, new string('a', 201)));
    }

    [Fact]
    public void SendDay_SendsEveryOpenTaskToday()
    {
        var service = NewService();

        Assert.Null(service.SendDay("Ashton", "Weile", null));

        Assert.Equal(2, service.GetBoard("Ashton", "Weile").Outgoing.Count);
    }

    [Theory]
    [InlineData(true, "Accepted", 3)]
    [InlineData(false, "Declined", 2)]
    public void Respond_RecordsResult(bool accept, string result, int weileTotal)
    {
        var service = NewService();
        service.SendTask("Ashton", "Weile", 1, null);
        var request = service.GetBoard("Weile", "Ashton").Incoming[0];

        Assert.Null(service.Respond("Weile", request.Id, accept));

        var board = service.GetBoard("Ashton", "Weile");
        Assert.Equal(result, Assert.Single(board.History).Result);
        Assert.Equal(weileTotal, board.BuddyTotal);
    }

    [Fact]
    public void Request_ReturnsAfterTwoMinutes()
    {
        var clock = new MovingClock();
        var service = NewService(clock);
        service.SendTask("Ashton", "Weile", 1, null);

        clock.Now = clock.Now.AddMinutes(2);

        var board = service.GetBoard("Ashton", "Weile");
        Assert.Empty(board.Outgoing);
        Assert.Equal("Returned (no response)", Assert.Single(board.History).Result);
    }

    [Fact]
    public void Handover_IsQueuedForTheActivityLogOnce()
    {
        var service = NewService();
        service.SendTask("Ashton", "Weile", 1, null);

        Assert.Single(service.TakeLogEntries());
        Assert.Empty(service.TakeLogEntries());
    }

    [Fact]
    public void NoBuddy_CannotSend()
    {
        var service = NewService();

        Assert.NotNull(service.SendTask("Ashton", null, 1, null));
        Assert.NotNull(service.SendDay("Ashton", null, null));
    }

    private static PlanTask Plan(int id, TaskCategory category, int daysAhead = 0) =>
        new(id, $"Task {id}", "Blk 1", category, TaskPriority.High,
            Today, Today.AddDays(daysAhead), 1, PlanTaskStatus.Open);

    private sealed class MovingClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 2, 1, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
