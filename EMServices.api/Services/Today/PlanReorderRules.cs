namespace EMServices.Api.Services.Today;

public sealed record MoveResult(
    bool Succeeded,
    IReadOnlyList<int> NewOrder,
    MoveFailure? Failure,
    string Message)
{
    public static MoveResult Success(IReadOnlyList<int> newOrder) =>
        new(true, newOrder, null, string.Empty);

    public static MoveResult Fail(MoveFailure failure, string message) =>
        new(false, [], failure, message);
}

public static class PlanReorderRules
{
    public const string SafetyFirstMessage = "Safety tasks must stay above other tasks.";
    public const string AlreadyFirstMessage = "This task is already first.";
    public const string AlreadyLastMessage = "This task is already last.";
    public const string NotFoundMessage = "Task not found.";

    public static MoveResult Move(IReadOnlyList<PlanTask> orderedTasks, int taskId, MoveDirection direction)
    {
        var index = IndexOf(orderedTasks, taskId);
        if (index < 0)
        {
            return MoveResult.Fail(MoveFailure.NotFound, NotFoundMessage);
        }

        var neighbourIndex = direction switch
        {
            MoveDirection.Up => index - 1,
            MoveDirection.Down => index + 1,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown move direction.")
        };

        if (neighbourIndex < 0)
        {
            return MoveResult.Fail(MoveFailure.AlreadyFirst, AlreadyFirstMessage);
        }

        if (neighbourIndex >= orderedTasks.Count)
        {
            return MoveResult.Fail(MoveFailure.AlreadyLast, AlreadyLastMessage);
        }

        var newOrder = orderedTasks.ToList();
        (newOrder[index], newOrder[neighbourIndex]) = (newOrder[neighbourIndex], newOrder[index]);

        return KeepsSafetyFirst(newOrder)
            ? MoveResult.Success(newOrder.Select(task => task.Id).ToArray())
            : MoveResult.Fail(MoveFailure.SafetyFirst, SafetyFirstMessage);
    }

    private static int IndexOf(IReadOnlyList<PlanTask> tasks, int taskId)
    {
        for (var index = 0; index < tasks.Count; index++)
        {
            if (tasks[index].Id == taskId)
            {
                return index;
            }
        }

        return -1;
    }

    private static bool KeepsSafetyFirst(IReadOnlyList<PlanTask> tasks)
    {
        var seenOtherCategory = false;

        foreach (var task in tasks)
        {
            if (task.Category != TaskCategory.Safety)
            {
                seenOtherCategory = true;
            }
            else if (seenOtherCategory)
            {
                return false;
            }
        }

        return true;
    }
}