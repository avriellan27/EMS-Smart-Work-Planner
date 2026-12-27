using EMServices.Api.Dtos;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

// Replaced by the group's real officer directory, leave status, and task assignments.
public sealed class SampleOfficerDirectory : IOfficerDirectory
{
    private static readonly OfficerProfile[] Officers =
    [
        new("Ashton", "Ashton", false),
        new("Weile", "Weile", false),
        new("Mei Ling", "Mei Ling", true)
    ];

    public OfficerProfile? Find(string officerId) =>
        Officers.FirstOrDefault(officer => string.Equals(officer.Id, officerId, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<OfficerBoardItemDto> BuildBoard(IReadOnlyList<PlanTask> tasks, DateOnly today)
    {
        var plannedToday = tasks
            .Where(task => task.ScheduledDate <= today)
            .Where(task => task.Status is not PlanTaskStatus.Completed and not PlanTaskStatus.PendingTakeover)
            .ToArray();
        var inProgress = tasks
            .Where(task => task.Status == PlanTaskStatus.InProgress)
            .OrderBy(task => task.Priority)
            .ThenBy(task => task.DueDate)
            .ThenBy(task => task.Id)
            .FirstOrDefault();

        return Officers.Select(officer =>
        {
            var officerTasks = string.Equals(officer.Id, "Ashton", StringComparison.Ordinal)
                ? plannedToday
                : [];
            var officerFocus = string.Equals(officer.Id, "Ashton", StringComparison.Ordinal)
                ? inProgress
                : null;
            var focus = officerFocus?.Title ?? "No active task";
            return new OfficerBoardItemDto(
                officer.Name,
                GetInitials(officer.Name),
                focus,
                officerFocus is null ? "Available" : "In progress",
                officer.IsOnLeave ? "On leave" : "On duty",
                officerTasks.Sum(task => task.EffortHours));
        }).ToArray();
    }

    private static string GetInitials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => char.ToUpperInvariant(part[0])));
}
