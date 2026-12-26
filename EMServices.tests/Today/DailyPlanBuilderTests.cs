using EMServices.Api.Services.Today;

namespace EMServices.tests.Today;

public sealed class DailyPlanBuilderTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);

    private readonly DailyPlanBuilder _builder = new(new PlanSettings());

    [Fact]
    public void Build_SafetyTaskAlwaysRanksBeforeUrgent()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, TaskCategory.ResidentUrgent),
            MakeTask(2, TaskCategory.Safety)
        ], Today);

        Assert.Equal(TaskCategory.Safety, plan.Items[0].Task.Category);
        Assert.Equal(TaskCategory.ResidentUrgent, plan.Items[1].Task.Category);
    }

    [Fact]
    public void Build_DueDateBreaksTiesWithinCategory()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, TaskCategory.Maintenance, dueDate: Today.AddDays(2)),
            MakeTask(2, TaskCategory.Maintenance, dueDate: Today.AddDays(1))
        ], Today);

        Assert.Equal([2, 1], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_PriorityBreaksTiesWhenDueDatesMatch()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, TaskCategory.Maintenance, priority: TaskPriority.Low),
            MakeTask(2, TaskCategory.Maintenance, priority: TaskPriority.High)
        ], Today);

        Assert.Equal([2, 1], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_EmptyListHasNoPlannedHoursAndIsNotOverloaded()
    {
        var plan = _builder.Build([], Today);

        Assert.Empty(plan.Items);
        Assert.Equal(0, plan.PlannedHours);
        Assert.False(plan.IsOverloaded);
    }

    [Fact]
    public void Build_ExactlyEightHoursIsNotOverloaded()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, effortHours: 3.5),
            MakeTask(2, effortHours: 4.5)
        ], Today);

        Assert.Equal(8, plan.Items.Sum(item => item.Task.EffortHours));
        Assert.False(plan.IsOverloaded);
    }

    [Fact]
    public void Build_MoreThanEightHoursIsOverloaded()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, effortHours: 3.5),
            MakeTask(2, effortHours: 4.5),
            MakeTask(3, effortHours: 0.5)
        ], Today);

        Assert.True(plan.IsOverloaded);
    }

    [Fact]
    public void Build_FirstTaskStartsAtNine()
    {
        var plan = _builder.Build([MakeTask(1)], Today);

        Assert.Equal(new TimeOnly(9, 0), Assert.Single(plan.Items).Start);
    }

    [Fact]
    public void Build_TaskThatWouldOverlapLunchStartsAtThirteenThirty()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, effortHours: 3.5),
            MakeTask(2, effortHours: 1)
        ], Today);

        Assert.Equal(new TimeOnly(13, 30), plan.Items[1].Start);
    }

    [Fact]
    public void Build_OverflowDoesNotContainSafetyWhenMaintenanceIsScheduled()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, TaskCategory.Maintenance, effortHours: 2),
            MakeTask(2, TaskCategory.Safety, effortHours: 1),
            MakeTask(3, TaskCategory.ResidentUrgent, effortHours: 1),
            MakeTask(4, TaskCategory.Maintenance, effortHours: 8)
        ], Today);

        Assert.Contains(plan.Items, item => item.Task.Category == TaskCategory.Maintenance);
        Assert.DoesNotContain(plan.OverflowItems, task => task.Category == TaskCategory.Safety);
    }

    [Fact]
    public void Build_CompletedAndPendingTakeoverTasksAreExcluded()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, status: PlanTaskStatus.Completed),
            MakeTask(2, status: PlanTaskStatus.PendingTakeover),
            MakeTask(3)
        ], Today);

        Assert.Equal([3], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_OverdueReasonIncludesOverduePrefixAndCategoryReason()
    {
        var plan = _builder.Build(
        [MakeTask(1, TaskCategory.ResidentUrgent, dueDate: Today.AddDays(-3))], Today);

        var item = Assert.Single(plan.Items);
        Assert.True(item.IsOverdue);
        Assert.Equal(
            "Overdue by 3 day(s). Resident urgent: a resident is waiting, due 15 Dec.",
            item.Reason);
    }

    [Fact]
    public void Build_UsesCorrectReasonForEachCategory()
    {
        var plan = _builder.Build(
        [
            MakeTask(1, TaskCategory.Maintenance),
            MakeTask(2, TaskCategory.ResidentUrgent),
            MakeTask(3, TaskCategory.Safety)
        ], Today);

        Assert.Equal(
            "Safety first: safety work always ranks above other tasks.",
            plan.Items[0].Reason);
        Assert.Equal(
            "Resident urgent: a resident is waiting, due 18 Dec.",
            plan.Items[1].Reason);
        Assert.Equal(
            "Maintenance: planned work, due 18 Dec.",
            plan.Items[2].Reason);
    }

    private static PlanTask MakeTask(
        int id,
        TaskCategory category = TaskCategory.Maintenance,
        TaskPriority priority = TaskPriority.Medium,
        DateOnly? dueDate = null,
        DateOnly? scheduledDate = null,
        double effortHours = 1,
        PlanTaskStatus status = PlanTaskStatus.Open) =>
        new(
            id,
            $"Task {id}",
            "Block A",
            category,
            priority,
            dueDate ?? Today,
            scheduledDate ?? Today,
            effortHours,
            status);
}
