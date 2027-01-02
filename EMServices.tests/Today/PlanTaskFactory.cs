using EMServices.Api.Services.Today;

namespace EMServices.tests.Today;

internal static class PlanTaskFactory
{
    public static readonly DateOnly TestDay = new(2026, 12, 18);

    public static PlanTask Make(
        int id,
        TaskCategory category = TaskCategory.Maintenance,
        double effortHours = 1) =>
        new(
            id,
            $"Task {id}",
            "Block A",
            category,
            TaskPriority.Medium,
            TestDay,
            TestDay,
            effortHours,
            PlanTaskStatus.Open);
}