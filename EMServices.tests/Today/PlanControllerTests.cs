using EMServices.Api.Controllers;
using EMServices.Api.Dtos.Today;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.tests.Today;

public sealed class PlanControllerTests
{
    [Fact]
    public async Task GetToday_UsesSingaporeDateFromTimeProvider()
    {
        var controller = new PlanController(
            new StubTodaySampleTaskSource(),
            new DailyPlanBuilder(new PlanSettings()),
            new InMemoryPlanOrderStore(),
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 17, 16, 30, 0, TimeSpan.Zero)));

        var actionResult = await controller.GetToday(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<TodayPlanResponse>(okResult.Value);
        Assert.Equal("2026-12-18", response.Date);
        Assert.NotEmpty(response.Items);
    }
}

public sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}