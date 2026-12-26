namespace EMServices.Api.Services.Today;

public sealed record PlanTask(
    int Id,
    string Title,
    string Block,
    TaskCategory Category,
    TaskPriority Priority,
    DateOnly DueDate,
    DateOnly ScheduledDate,
    double EffortHours,
    PlanTaskStatus Status);
