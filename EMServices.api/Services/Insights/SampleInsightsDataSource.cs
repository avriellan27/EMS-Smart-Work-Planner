using EMServices.Api.Models.Insights;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services.Insights;

public sealed class SampleInsightsDataSource(
    ITodaySampleTaskSource todayTaskSource,
    TimeProvider timeProvider) : IInsightsDataSource
{
    private static readonly TimeZoneInfo SingaporeTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Singapore");

    public async Task<IReadOnlyList<InsightsTaskRecord>> GetRecordsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var singaporeNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
        var today = DateOnly.FromDateTime(singaporeNow.DateTime);
        var records = new List<InsightsTaskRecord>
        {
            new(1001, today.AddDays(-2), "Ashton", TaskCategory.Safety, 900, true, today.AddDays(-1)),
            new(1002, today.AddDays(-6), "Ashton", TaskCategory.ResidentUrgent, 1000, false, null),
            new(1003, today.AddDays(-13), "Ashton", TaskCategory.Maintenance, 600, true, today.AddDays(-9)),
            new(1004, today.AddDays(-21), "Ashton", TaskCategory.Maintenance, 300, true, today.AddDays(1)),
            new(2001, today.AddDays(-3), "Weile", TaskCategory.ResidentUrgent, 1200, true, today.AddDays(-3)),
            new(2002, today.AddDays(-10), "Weile", TaskCategory.Maintenance, 400, false, null)
        };

        var todayTasks = await todayTaskSource.GetTasksAsync(today, cancellationToken);
        records.AddRange(todayTasks.Select(task => new InsightsTaskRecord(
            task.Id,
            task.ScheduledDate,
            "Ashton",
            task.Category,
            SampleUnitsFor(task.Category),
            task.Status == PlanTaskStatus.Completed,
            task.Status == PlanTaskStatus.Completed ? task.ScheduledDate : null)));

        return records
            .Where(record => record.Date >= from && record.Date <= to)
            .ToArray();
    }

    private static int SampleUnitsFor(TaskCategory category) => category switch
    {
        TaskCategory.Safety => 700,
        TaskCategory.ResidentUrgent => 400,
        TaskCategory.Maintenance => 250,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown task category.")
    };
}
