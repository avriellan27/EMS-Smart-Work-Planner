using System.Globalization;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Dtos.Today;

public sealed record TodayPlanResponse(
    string Date,
    IReadOnlyList<PlannedTaskDto> Items,
    IReadOnlyList<OverflowTaskDto> OverflowItems,
    string LunchStart,
    string LunchEnd,
    double PlannedHours,
    double FreeBufferHours,
    double CapacityHours,
    bool IsOverloaded,
    bool IsReordered);

public sealed record PlannedTaskDto(
    int Rank,
    int Id,
    string Title,
    string Block,
    string Category,
    string Priority,
    string Start,
    string End,
    double EffortHours,
    string Reason,
    bool IsOverdue);

public sealed record OverflowTaskDto(
    int Id,
    string Title,
    string Block,
    string Category,
    string Priority,
    double EffortHours);

public static class TodayPlanMapper
{
    public static TodayPlanResponse ToResponse(DailyPlan plan, bool isReordered = false) => new(
        plan.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        plan.Items.Select(item => new PlannedTaskDto(
            item.Rank,
            item.Task.Id,
            item.Task.Title,
            item.Task.Block,
            item.Task.Category.ToString(),
            item.Task.Priority.ToString(),
            item.Start.ToString("HH:mm", CultureInfo.InvariantCulture),
            item.End.ToString("HH:mm", CultureInfo.InvariantCulture),
            item.Task.EffortHours,
            item.Reason,
            item.IsOverdue)).ToArray(),
        plan.OverflowItems.Select(task => new OverflowTaskDto(
            task.Id,
            task.Title,
            task.Block,
            task.Category.ToString(),
            task.Priority.ToString(),
            task.EffortHours)).ToArray(),
        plan.LunchStart.ToString("HH:mm", CultureInfo.InvariantCulture),
        plan.LunchEnd.ToString("HH:mm", CultureInfo.InvariantCulture),
        plan.PlannedHours,
        plan.FreeBufferHours,
        plan.CapacityHours,
        plan.IsOverloaded,
        isReordered);
}