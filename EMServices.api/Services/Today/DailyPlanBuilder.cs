namespace EMServices.Api.Services.Today;

public sealed class DailyPlanBuilder(PlanSettings settings)
{
    public DailyPlan Build(IReadOnlyList<PlanTask> tasks, DateOnly today, IReadOnlyList<int>? customOrder = null)
    {
        var rankedTasks = tasks
            .Where(task => task.Status is not PlanTaskStatus.Completed and not PlanTaskStatus.PendingTakeover)
            .Where(task => task.ScheduledDate <= today)
            .OrderBy(task => task.Category)
            .ThenBy(task => task.DueDate)
            .ThenBy(task => task.Priority)
            .ThenBy(task => task.Id)
            .ToArray();

        var includedTasks = ApplyCustomOrder(rankedTasks, customOrder);

        var totalHours = includedTasks.Sum(task => task.EffortHours);
        var plannedTasks = new List<PlannedTask>();
        var overflowTasks = new List<PlanTask>();
        var nextStart = settings.WorkdayStart;
        var overflowStarted = false;

        for (var index = 0; index < includedTasks.Length; index++)
        {
            var task = includedTasks[index];
            var duration = TimeSpan.FromHours(task.EffortHours);
            var proposedEnd = nextStart.Add(duration);

            if (overflowStarted || proposedEnd > settings.WorkdayEnd)
            {
                overflowStarted = true;
                overflowTasks.Add(task);
                continue;
            }

            if (nextStart < settings.LunchEnd && proposedEnd > settings.LunchStart)
            {
                nextStart = settings.LunchEnd;
                proposedEnd = nextStart.Add(duration);
            }

            if (proposedEnd > settings.WorkdayEnd)
            {
                overflowStarted = true;
                overflowTasks.Add(task);
                continue;
            }

            var isOverdue = task.DueDate < today;
            plannedTasks.Add(new PlannedTask(
                index + 1,
                task,
                nextStart,
                proposedEnd,
                BuildReason(task, today, isOverdue),
                isOverdue));
            nextStart = proposedEnd;
        }

        var plannedHours = plannedTasks.Sum(item => item.Task.EffortHours);

        return new DailyPlan(
            today,
            plannedTasks,
            overflowTasks,
            settings.LunchStart,
            settings.LunchEnd,
            plannedHours,
            Math.Max(0, settings.CapacityHours - totalHours),
            settings.CapacityHours,
            totalHours > settings.CapacityHours);
    }

    private static PlanTask[] ApplyCustomOrder(PlanTask[] rankedTasks, IReadOnlyList<int>? customOrder)
    {
        if (customOrder is null || customOrder.Count != rankedTasks.Length)
        {
            return rankedTasks;
        }

        var tasksById = rankedTasks.ToDictionary(task => task.Id);
        var matchesIncludedTasks = customOrder.Distinct().Count() == customOrder.Count
            && customOrder.All(tasksById.ContainsKey);

        return matchesIncludedTasks
            ? customOrder.Select(id => tasksById[id]).ToArray()
            : rankedTasks;
    }

    private static string BuildReason(PlanTask task, DateOnly today, bool isOverdue)
    {
        var reason = task.Category switch
        {
            TaskCategory.Safety => "Safety first: safety work always ranks above other tasks.",
            TaskCategory.ResidentUrgent => $"Resident urgent: a resident is waiting, due {task.DueDate.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture)}.",
            TaskCategory.Maintenance => $"Maintenance: planned work, due {task.DueDate.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture)}.",
            _ => throw new ArgumentOutOfRangeException(nameof(task.Category), task.Category, "Unknown task category.")
        };

        return isOverdue
            ? $"Overdue by {today.DayNumber - task.DueDate.DayNumber} day(s). {reason}"
            : reason;
    }
}