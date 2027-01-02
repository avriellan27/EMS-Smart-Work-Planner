using EMServices.Api.Controllers;
using EMServices.Api.Dtos.Today;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.tests.Today;

public sealed class PlanMoveEndpointTests
{
    private static PlanController CreateController() => new(
        new StubTodaySampleTaskSource(),
        new DailyPlanBuilder(new PlanSettings()),
        new InMemoryPlanOrderStore(),
        new FakeTimeProvider(new DateTimeOffset(2026, 12, 17, 16, 30, 0, TimeSpan.Zero)));

    private static async Task<TodayPlanResponse> GetPlanAsync(PlanController controller)
    {
        var actionResult = await controller.GetToday(CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        return Assert.IsType<TodayPlanResponse>(okResult.Value);
    }

    [Theory]
    [InlineData("Up")]
    [InlineData("up")]
    public async Task Move_ValidMove_Returns200WithTheNewOrder(string direction)
    {
        var controller = CreateController();
        var ids = (await GetPlanAsync(controller)).Items.Select(item => item.Id).ToArray();

        var actionResult = await controller.Move(new MoveTaskRequest(ids[2], direction), CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var plan = Assert.IsType<TodayPlanResponse>(okResult.Value);
        Assert.Equal([ids[0], ids[2], ids[1]], plan.Items.Select(item => item.Id));
        Assert.True(plan.IsReordered);
    }

    [Fact]
    public async Task Move_NonSafetyTaskAboveSafetyTask_Returns400AndKeepsTheOrder()
    {
        var controller = CreateController();
        var ids = (await GetPlanAsync(controller)).Items.Select(item => item.Id).ToArray();

        var actionResult = await controller.Move(new MoveTaskRequest(ids[1], "Up"), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal("Move not allowed", problem.Title);
        Assert.Equal("Safety tasks must stay above other tasks.", problem.Detail);

        var planAfter = await GetPlanAsync(controller);
        Assert.Equal(ids, planAfter.Items.Select(item => item.Id));
        Assert.False(planAfter.IsReordered);
    }

    [Fact]
    public async Task Move_FirstTaskUp_Returns400()
    {
        var controller = CreateController();
        var ids = (await GetPlanAsync(controller)).Items.Select(item => item.Id).ToArray();

        var actionResult = await controller.Move(new MoveTaskRequest(ids[0], "Up"), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal("This task is already first.", problem.Detail);
    }

    [Fact]
    public async Task Move_UnknownTaskId_Returns404()
    {
        var controller = CreateController();

        var actionResult = await controller.Move(new MoveTaskRequest(int.MaxValue, "Up"), CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var problem = Assert.IsType<ProblemDetails>(notFound.Value);
        Assert.Equal("Task not found.", problem.Detail);
    }

    [Fact]
    public async Task Move_InvalidDirection_Returns400()
    {
        var controller = CreateController();
        var ids = (await GetPlanAsync(controller)).Items.Select(item => item.Id).ToArray();

        var actionResult = await controller.Move(new MoveTaskRequest(ids[1], "Sideways"), CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var problem = Assert.IsType<ProblemDetails>(badRequest.Value);
        Assert.Equal("Invalid direction", problem.Title);
    }

    [Fact]
    public async Task GetToday_AfterAMove_ReportsIsReordered()
    {
        var controller = CreateController();
        var before = await GetPlanAsync(controller);
        var ids = before.Items.Select(item => item.Id).ToArray();

        await controller.Move(new MoveTaskRequest(ids[2], "Up"), CancellationToken.None);
        var after = await GetPlanAsync(controller);

        Assert.False(before.IsReordered);
        Assert.True(after.IsReordered);
        Assert.Equal([ids[0], ids[2], ids[1]], after.Items.Select(item => item.Id));
    }
}