namespace EMServices.Api.Services.Today;

public sealed record PlanSettings
{
    public TimeOnly WorkdayStart { get; init; } = new(9, 0);
    public TimeOnly WorkdayEnd { get; init; } = new(18, 0);
    public TimeOnly LunchStart { get; init; } = new(12, 30);
    public TimeOnly LunchEnd { get; init; } = new(13, 30);

    public double CapacityHours =>
        (WorkdayEnd - WorkdayStart - (LunchEnd - LunchStart)).TotalHours;
}
