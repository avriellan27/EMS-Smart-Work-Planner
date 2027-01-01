namespace EMServices.Web.Services.Today;

public enum MoveOutcome
{
    Moved,
    Rejected,
    Failed
}

public sealed record MoveTaskResult(MoveOutcome Outcome, string Message);