using EMServices.Api.Services.Buddy;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

public sealed record SendTaskRequest(string Officer, int? TaskId, string? Note);
public sealed record SendDayRequest(string Officer, string? Note);
public sealed record RespondRequest(string Officer, int RequestId, bool Accept);
public sealed record TimeoutRequest(string Officer, int RequestId);

[ApiController]
[Route("api/buddy")]
public class BuddyController(BuddyService buddyService) : ControllerBase
{
    [HttpGet]
    public ActionResult<BuddyBoard> Get(string? officer) => Ok(buddyService.GetBoard(officer));

    [HttpPost("task")]
    public IActionResult SendTask(SendTaskRequest request) =>
        Result(buddyService.SendTask(request.Officer, request.TaskId, request.Note));

    [HttpPost("day")]
    public IActionResult SendDay(SendDayRequest request) =>
        Result(buddyService.SendDay(request.Officer, request.Note));

    [HttpPost("respond")]
    public IActionResult Respond(RespondRequest request) =>
        Result(buddyService.Respond(request.Officer, request.RequestId, request.Accept));

    [HttpPost("timeout")]
    public IActionResult Timeout(TimeoutRequest request) =>
        Result(buddyService.Timeout(request.Officer, request.RequestId));

    [HttpPost("reset")]
    public IActionResult Reset()
    {
        buddyService.Reset();
        return NoContent();
    }

    private IActionResult Result(string? error) =>
        error is null ? NoContent() : BadRequest(new { error });
}
