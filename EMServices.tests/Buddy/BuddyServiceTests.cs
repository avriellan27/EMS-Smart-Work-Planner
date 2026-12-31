using EMServices.Api.Services.Buddy;

namespace EMServices.tests.Buddy;

public sealed class BuddyServiceTests
{
    private static BuddyService NewService() => new(new MovingClock());

    [Fact]
    public void SendTask_WaitsForBuddy()
    {
        var service = NewService();

        Assert.Null(service.SendTask("Ashton", 1, "Please help"));

        Assert.Single(service.GetBoard("Ashton").Outgoing);
        Assert.Single(service.GetBoard("Weile").Incoming);
        Assert.DoesNotContain(service.GetBoard("Ashton").MyTasks, task => task.Id == 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(20)]
    [InlineData(999)]
    public void SendTask_RejectsMissingOrOtherPeoplesTask(int? taskId)
    {
        var service = NewService();

        Assert.NotNull(service.SendTask("Ashton", taskId, null));
        Assert.Empty(service.GetBoard("Ashton").Outgoing);
    }

    [Fact]
    public void SendTask_RejectsLongNote()
    {
        Assert.NotNull(NewService().SendTask("Ashton", 1, new string('a', 201)));
    }

    [Fact]
    public void SendDay_SendsEveryOpenTaskToday()
    {
        var service = NewService();

        Assert.Null(service.SendDay("Ashton", null));

        Assert.Equal(4, service.GetBoard("Ashton").Outgoing.Count);
    }

    [Theory]
    [InlineData(true, "Accepted", 9)]
    [InlineData(false, "Declined", 8)]
    public void Respond_RecordsResult(bool accept, string result, int weileTotal)
    {
        var service = NewService();
        service.SendTask("Ashton", 1, null);
        var request = service.GetBoard("Weile").Incoming[0];

        Assert.Null(service.Respond("Weile", request.Id, accept));

        var board = service.GetBoard("Ashton");
        Assert.Equal(result, Assert.Single(board.History).Result);
        Assert.Equal(weileTotal, board.BuddyTotal);
    }

    [Fact]
    public void Respond_OnlyTheReceiverCanReply()
    {
        var service = NewService();
        service.SendTask("Ashton", 1, null);
        var request = service.GetBoard("Ashton").Outgoing[0];

        Assert.NotNull(service.Respond("Ashton", request.Id, true));
    }

    [Fact]
    public void Request_ReturnsAfterTwoMinutes()
    {
        var clock = new MovingClock();
        var service = new BuddyService(clock);
        service.SendTask("Ashton", 1, null);

        clock.Now = clock.Now.AddMinutes(2);

        var board = service.GetBoard("Ashton");
        Assert.Empty(board.Outgoing);
        Assert.Contains(board.MyTasks, task => task.Id == 1);
        Assert.Equal("Returned (no response)", Assert.Single(board.History).Result);
    }

    private sealed class MovingClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 31, 1, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
