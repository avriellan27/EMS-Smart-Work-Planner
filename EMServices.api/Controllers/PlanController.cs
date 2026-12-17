using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

[ApiController]
[Route("api/plan")]
public class PlanController : ControllerBase
{
    [HttpGet("today")]
    public IActionResult GetToday()
    {
        var tasks = new[]
        {
            new { Id = 1, Title = "Lift fault investigation", Category = "Safety", EffortHours = 2.0 },
            new { Id = 2, Title = "Water leak", Category = "Resident Urgent", EffortHours = 1.5 }
        };
        return Ok(tasks);
    }
}