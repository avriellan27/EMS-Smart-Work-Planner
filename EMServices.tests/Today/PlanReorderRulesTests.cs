using EMServices.Api.Services.Today;
using static EMServices.tests.Today.PlanTaskFactory;

namespace EMServices.tests.Today;

public sealed class PlanReorderRulesTests
{
    [Fact]
    public void Move_Up_SwapsWithTheTaskAbove()
    {
        var result = PlanReorderRules.Move([Make(1), Make(2), Make(3)], 2, MoveDirection.Up);

        Assert.True(result.Succeeded);
        Assert.Equal([2, 1, 3], result.NewOrder);
    }

    [Fact]
    public void Move_Down_SwapsWithTheTaskBelow()
    {
        var result = PlanReorderRules.Move([Make(1), Make(2), Make(3)], 2, MoveDirection.Down);

        Assert.True(result.Succeeded);
        Assert.Equal([1, 3, 2], result.NewOrder);
    }

    [Fact]
    public void Move_FirstTaskUp_IsRejectedAsAlreadyFirst()
    {
        var result = PlanReorderRules.Move([Make(1), Make(2)], 1, MoveDirection.Up);

        Assert.False(result.Succeeded);
        Assert.Equal(MoveFailure.AlreadyFirst, result.Failure);
        Assert.Equal("This task is already first.", result.Message);
    }

    [Fact]
    public void Move_LastTaskDown_IsRejectedAsAlreadyLast()
    {
        var result = PlanReorderRules.Move([Make(1), Make(2)], 2, MoveDirection.Down);

        Assert.False(result.Succeeded);
        Assert.Equal(MoveFailure.AlreadyLast, result.Failure);
        Assert.Equal("This task is already last.", result.Message);
    }

    [Fact]
    public void Move_NonSafetyTaskAboveSafetyTask_IsRejected()
    {
        var result = PlanReorderRules.Move(
            [Make(1, TaskCategory.Safety), Make(2, TaskCategory.ResidentUrgent)],
            2,
            MoveDirection.Up);

        Assert.False(result.Succeeded);
        Assert.Equal(MoveFailure.SafetyFirst, result.Failure);
        Assert.Equal("Safety tasks must stay above other tasks.", result.Message);
    }

    [Fact]
    public void Move_SafetyTaskBelowNonSafetyTask_IsRejected()
    {
        var result = PlanReorderRules.Move(
            [Make(1, TaskCategory.Safety), Make(2, TaskCategory.Maintenance)],
            1,
            MoveDirection.Down);

        Assert.False(result.Succeeded);
        Assert.Equal(MoveFailure.SafetyFirst, result.Failure);
    }

    [Fact]
    public void Move_SafetyTaskAboveAnotherSafetyTask_IsAllowed()
    {
        var result = PlanReorderRules.Move(
            [Make(1, TaskCategory.Safety), Make(2, TaskCategory.Safety)],
            2,
            MoveDirection.Up);

        Assert.True(result.Succeeded);
        Assert.Equal([2, 1], result.NewOrder);
    }

    [Fact]
    public void Move_ResidentUrgentAboveMaintenance_IsAllowed()
    {
        var result = PlanReorderRules.Move(
            [Make(1, TaskCategory.ResidentUrgent), Make(2, TaskCategory.Maintenance)],
            2,
            MoveDirection.Up);

        Assert.True(result.Succeeded);
        Assert.Equal([2, 1], result.NewOrder);
    }

    [Fact]
    public void Move_UnknownTaskId_IsNotFound()
    {
        var result = PlanReorderRules.Move([Make(1), Make(2)], 99, MoveDirection.Up);

        Assert.False(result.Succeeded);
        Assert.Equal(MoveFailure.NotFound, result.Failure);
        Assert.Equal("Task not found.", result.Message);
    }
}