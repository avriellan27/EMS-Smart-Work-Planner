using EMServices.Api.Dtos;
using EMServices.Api.Models.Entities;
using EMServices.Api.Services.Accounts;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

public sealed class SampleOfficerDirectory(AccountService accounts) : IOfficerDirectory
{
    // This leave flag stands in for the real user-model leave feature.
    private static readonly HashSet<string> SampleOnLeaveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Mei Ling"
    };

    public OfficerProfile? Find(string officerId)
    {
        var account = accounts.FindByName(officerId);
        if (account is null || account.Role != Roles.Officer)
        {
            return null;
        }

        return new OfficerProfile(account.Id.ToString(), account.Name, IsOnLeave(account.Name));
    }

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

        var officerNames = accounts.OfficerNames();
        var officers = accounts.All()
            .Where(account => account.Role == Roles.Officer)
            .Where(account => officerNames.Contains(account.Name, StringComparer.OrdinalIgnoreCase))
            .OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
            .Select(account => accounts.FindByName(account.Name))
            .Where(account => account is not null)
            .Select(account => account!)
            .ToArray();

        return officers.Select(officer =>
        {
            // This task-load mapping stands in for the real task-assignee feature.
            var officerTasks = string.Equals(officer.Name, "Ashton", StringComparison.OrdinalIgnoreCase)
                ? plannedToday
                : [];
            var officerFocus = string.Equals(officer.Name, "Ashton", StringComparison.OrdinalIgnoreCase)
                ? inProgress
                : null;
            var focus = officerFocus?.Title ?? "No active task";
            var isOnLeave = IsOnLeave(officer.Name);
            return new OfficerBoardItemDto(
                officer.Name,
                GetInitials(officer.Name),
                focus,
                officerFocus is null ? "Available" : "In progress",
                isOnLeave ? "On leave" : "On duty",
                officerTasks.Sum(task => task.EffortHours));
        }).ToArray();
    }

    private static bool IsOnLeave(string name) => SampleOnLeaveNames.Contains(name);

    private static string GetInitials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => char.ToUpperInvariant(part[0])));
}
