namespace EMServices.Api.Services.Today;

public interface ITodaySampleTaskSource
{
    Task<IReadOnlyList<PlanTask>> GetTasksAsync(DateOnly today, CancellationToken cancellationToken = default);
}
