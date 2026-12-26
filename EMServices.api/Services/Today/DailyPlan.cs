namespace EMServices.Api.Services.Today;

public sealed record PlannedTask(
    int Rank,
    PlanTask Task,
    TimeOnly Start,
    TimeOnly End,
    string Reason,
    bool IsOverdue);

public sealed record DailyPlan(
    DateOnly Date,
    IReadOnlyList<PlannedTask> Items,
    IReadOnlyList<PlanTask> OverflowItems,
    TimeOnly LunchStart,
    TimeOnly LunchEnd,
    double PlannedHours,
    double FreeBufferHours,
    double CapacityHours,
    bool IsOverloaded);
