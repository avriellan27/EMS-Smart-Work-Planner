using EMServices.Api.Dtos.Today;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

[ApiController]
[Route("api/plan")]
public class PlanController(
    ITodaySampleTaskSource taskSource,
    DailyPlanBuilder planBuilder,
    IPlanOrderStore orderStore,
    TimeProvider timeProvider) : ControllerBase
{
    // TODO(Faith): replace with the logged-in officer.
    private const string OfficerId = "ashton";

    private static readonly TimeZoneInfo SingaporeTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Singapore");

    [HttpGet("today")]
    public async Task<ActionResult<TodayPlanResponse>> GetToday(CancellationToken cancellationToken)
    {
        var today = GetSingaporeToday();
        var tasks = await taskSource.GetTasksAsync(today, cancellationToken);

        return Ok(BuildResponse(tasks, today));
    }

    [HttpPost("move")]
    public async Task<ActionResult<TodayPlanResponse>> Move(
        MoveTaskRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseDirection(request.Direction, out var direction))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid direction",
                Detail = "Direction must be Up or Down.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var today = GetSingaporeToday();
        var tasks = await taskSource.GetTasksAsync(today, cancellationToken);
        var currentPlan = BuildPlan(tasks, today);
        var result = PlanReorderRules.Move(GetOrderedTasks(currentPlan), request.TaskId, direction);

        if (result.Succeeded)
        {
            orderStore.Set(OfficerId, today, result.NewOrder);
            return Ok(BuildResponse(tasks, today));
        }

        if (result.Failure == MoveFailure.NotFound)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Task not found",
                Detail = result.Message,
                Status = StatusCodes.Status404NotFound
            });
        }

        return BadRequest(new ProblemDetails
        {
            Title = "Move not allowed",
            Detail = result.Message,
            Status = StatusCodes.Status400BadRequest
        });
    }

    private DateOnly GetSingaporeToday()
    {
        var singaporeNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
        return DateOnly.FromDateTime(singaporeNow.DateTime);
    }

    private DailyPlan BuildPlan(IReadOnlyList<PlanTask> tasks, DateOnly today) =>
        planBuilder.Build(tasks, today, orderStore.Get(OfficerId, today));

    private TodayPlanResponse BuildResponse(IReadOnlyList<PlanTask> tasks, DateOnly today)
    {
        var plan = BuildPlan(tasks, today);
        var defaultPlan = planBuilder.Build(tasks, today);
        var isReordered = !GetOrderedTasks(plan).Select(task => task.Id)
            .SequenceEqual(GetOrderedTasks(defaultPlan).Select(task => task.Id));

        return TodayPlanMapper.ToResponse(plan, isReordered);
    }

    private static PlanTask[] GetOrderedTasks(DailyPlan plan) =>
        plan.Items.Select(item => item.Task).Concat(plan.OverflowItems).ToArray();

    private static bool TryParseDirection(string? value, out MoveDirection direction)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "up":
                direction = MoveDirection.Up;
                return true;
            case "down":
                direction = MoveDirection.Down;
                return true;
            default:
                direction = default;
                return false;
        }
    }
}