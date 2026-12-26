using EMServices.Api.Dtos.Today;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

[ApiController]
[Route("api/plan")]
public class PlanController(
    ITodaySampleTaskSource taskSource,
    DailyPlanBuilder planBuilder,
    TimeProvider timeProvider) : ControllerBase
{
    private static readonly TimeZoneInfo SingaporeTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Singapore");

    [HttpGet("today")]
    public async Task<ActionResult<TodayPlanResponse>> GetToday(CancellationToken cancellationToken)
    {
        var singaporeNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
        var today = DateOnly.FromDateTime(singaporeNow.DateTime);
        var tasks = await taskSource.GetTasksAsync(today, cancellationToken);
        var plan = planBuilder.Build(tasks, today);

        return Ok(TodayPlanMapper.ToResponse(plan));
    }
}
