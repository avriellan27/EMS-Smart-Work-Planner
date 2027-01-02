using EMServices.Api.Services.Today;
using static EMServices.tests.Today.PlanTaskFactory;

namespace EMServices.tests.Today;

public sealed class DailyPlanBuilderCustomOrderTests
{
    private readonly DailyPlanBuilder _builder = new(new PlanSettings());

    [Fact]
    public void Build_ValidCustomOrder_ChangesOrderAndRecalculatesStartTimes()
    {
        PlanTask[] tasks = [Make(1), Make(2), Make(3)];

        var plan = _builder.Build(tasks, TestDay, [3, 1, 2]);

        Assert.Equal([3, 1, 2], plan.Items.Select(item => item.Task.Id));
        Assert.Equal(
            [new TimeOnly(9, 0), new TimeOnly(10, 0), new TimeOnly(11, 0)],
            plan.Items.Select(item => item.Start));
        Assert.Equal([1, 2, 3], plan.Items.Select(item => item.Rank));
    }

    [Fact]
    public void Build_CustomOrderWithUnknownTaskId_IsIgnored()
    {
        PlanTask[] tasks = [Make(1), Make(2), Make(3)];

        var plan = _builder.Build(tasks, TestDay, [1, 2, 99]);

        Assert.Equal([1, 2, 3], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_CustomOrderMissingATask_IsIgnored()
    {
        PlanTask[] tasks = [Make(1), Make(2), Make(3)];

        var plan = _builder.Build(tasks, TestDay, [3, 1]);

        Assert.Equal([1, 2, 3], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_CustomOrderWithDuplicateIds_IsIgnored()
    {
        PlanTask[] tasks = [Make(1), Make(2), Make(3)];

        var plan = _builder.Build(tasks, TestDay, [1, 1, 2]);

        Assert.Equal([1, 2, 3], plan.Items.Select(item => item.Task.Id));
    }

    [Fact]
    public void Build_NullCustomOrder_GivesTheSamePlanAsTheDefault()
    {
        PlanTask[] tasks = [Make(1), Make(2, TaskCategory.Safety), Make(3)];

        var defaultPlan = _builder.Build(tasks, TestDay);
        var nullOrderPlan = _builder.Build(tasks, TestDay, null);

        Assert.Equal(
            defaultPlan.Items.Select(item => item.Task.Id),
            nullOrderPlan.Items.Select(item => item.Task.Id));
        Assert.Equal(
            defaultPlan.Items.Select(item => item.Start),
            nullOrderPlan.Items.Select(item => item.Start));
    }

    [Fact]
    public void MoveLastScheduledTaskDown_SwapsItWithFirstOverflowTaskAndPushesItIntoOverflow()
    {
        PlanTask[] tasks = [Make(1, effortHours: 3), Make(2, effortHours: 2), Make(3, effortHours: 6)];
        var plan = _builder.Build(tasks, TestDay);

        Assert.Equal([1, 2], plan.Items.Select(item => item.Task.Id));
        Assert.Equal([3], plan.OverflowItems.Select(task => task.Id));

        var orderedTasks = plan.Items.Select(item => item.Task).Concat(plan.OverflowItems).ToArray();
        var result = PlanReorderRules.Move(orderedTasks, 2, MoveDirection.Down);

        Assert.True(result.Succeeded);
        Assert.Equal([1, 3, 2], result.NewOrder);

        var movedPlan = _builder.Build(tasks, TestDay, result.NewOrder);

        Assert.Equal([1], movedPlan.Items.Select(item => item.Task.Id));
        Assert.Equal([3, 2], movedPlan.OverflowItems.Select(task => task.Id));
    }
}