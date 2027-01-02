using EMServices.Api.Services.Accounts;
using EMServices.Api.Services.Buddy;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

public sealed record SendTaskRequest(string Officer, int? TaskId, string? Note);
public sealed record SendDayRequest(string Officer, string? Note);
public sealed record RespondRequest(string Officer, int RequestId, bool Accept);

// The buddy pairing comes from the shared accounts table (AccountService).
[ApiController]
[Route("api/buddy")]
public class BuddyController(
    BuddyService buddyService,
    AccountService accounts,
    ITodaySampleTaskSource taskSource,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BuddyBoard>> Get(string officer)
    {
        var buddy = accounts.BuddyNameOf(officer);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(TimeSpan.FromHours(8)).DateTime);
        var plan = await taskSource.GetTasksAsync(today);

        buddyService.AddTodayPlan(officer, plan);
        if (buddy is not null) buddyService.AddTodayPlan(buddy, plan);

        var board = buddyService.GetBoard(officer, buddy);
        SaveLog();
        return Ok(board);
    }

    [HttpPost("task")]
    public IActionResult SendTask(SendTaskRequest request) =>
        Result(buddyService.SendTask(
            request.Officer, accounts.BuddyNameOf(request.Officer), request.TaskId, request.Note));

    [HttpPost("day")]
    public IActionResult SendDay(SendDayRequest request) =>
        Result(buddyService.SendDay(request.Officer, accounts.BuddyNameOf(request.Officer), request.Note));

    [HttpPost("respond")]
    public IActionResult Respond(RespondRequest request) =>
        Result(buddyService.Respond(request.Officer, request.RequestId, request.Accept));

    private IActionResult Result(string? error)
    {
        SaveLog();
        return error is null ? NoContent() : BadRequest(new { error });
    }

    // The client keeps records, so each handover goes into the shared Activity Log
    private void SaveLog()
    {
        foreach (var (officer, action) in buddyService.TakeLogEntries())
            accounts.Log(officer, action);
    }
}
