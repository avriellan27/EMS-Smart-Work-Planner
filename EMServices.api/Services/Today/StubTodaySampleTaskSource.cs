namespace EMServices.Api.Services.Today;

public sealed class StubTodaySampleTaskSource : ITodaySampleTaskSource
{
    public Task<IReadOnlyList<PlanTask>> GetTasksAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        // TODO(Avriel): replace with the real task table
        IReadOnlyList<PlanTask> tasks =
        [
            new(1, "Check fire hose cabinet", "Blk 203 Level 5", TaskCategory.Safety, TaskPriority.High, today, today, 2, PlanTaskStatus.Open),
            new(2, "Refuse chute obstruction", "Blk 390 Level 4", TaskCategory.ResidentUrgent, TaskPriority.High, today.AddDays(-1), today, 1, PlanTaskStatus.Open),
            new(3, "Water seepage follow-up", "Blk 208 #05-112", TaskCategory.ResidentUrgent, TaskPriority.High, today, today, 1.5, PlanTaskStatus.Open),
            new(4, "Inspect roof drainage", "Blk 201 Rooftop", TaskCategory.Maintenance, TaskPriority.Medium, today.AddDays(2), today, 4, PlanTaskStatus.Open)
        ];

        return Task.FromResult(tasks);
    }
}
