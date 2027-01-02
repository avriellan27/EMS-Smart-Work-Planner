using EMServices.Web.Models.Auth;

namespace EMServices.web.Navigation;

// Roles = who sees the item. null means every signed in user.
// The menu only hides links. Program.cs is what actually blocks the page.
public sealed record NavMenuItem(string Key, string Label, string Page, string Icon, string[]? Roles = null)
{
    public bool IsVisibleTo(System.Security.Claims.ClaimsPrincipal user) =>
        Roles is null || Roles.Any(user.IsInRole);
}

public sealed record NavMenuGroup(string Title, IReadOnlyList<NavMenuItem> Items);

public static class NavMenu
{
    private static readonly string[] Staff = [Roles.Officer, Roles.Supervisor];
    private static readonly string[] OfficerOnly = [Roles.Officer];
    private static readonly string[] SupervisorOnly = [Roles.Supervisor];
    private static readonly string[] AdminOnly = [Roles.Admin];
    private static readonly string[] SupervisorOrAdmin = [Roles.Supervisor, Roles.Admin];

    public static IReadOnlyList<NavMenuGroup> Groups { get; } =
    [
        new("DAILY OPS",
        [
            new("Today", "Today", "/Today/Index", "bi-calendar-day", Staff),
            new("Planner", "Planner", "/Planner/Index", "bi-calendar-week", Staff),
            new("Tasks", "My Tasks", "/Tasks/Index", "bi-check2-square", Staff),
            new("WeekView", "Week View", "/WeekView/Index", "bi-calendar3-week", Staff)
        ]),
        new("COLLABORATION",
        [
            new("Buddy", "Buddy", "/Buddy/Index", "bi-people", OfficerOnly),
            new("OpsCentre", "Ops Centre", "/OpsCentre/Index", "bi-building-gear", Staff)
        ]),
        new("TEAM OPERATIONS",
        [
            new("Officers", "Manage Officers", "/Officers/Index", "bi-person-gear", SupervisorOnly)
        ]),
        new("SYSTEM",
        [
            new("Insights", "Insights", "/Insights/Index", "bi-graph-up-arrow", Staff),
            new("Admin", "Accounts", "/Admin/Index", "bi-shield-lock", AdminOnly)
        ]),
        new("ACCOUNT",
        [
            new("Notifications", "Notifications", "/Notifications/Index", "bi-bell"),
            new("ActivityLog", "Activity Log", "/ActivityLog/Index", "bi-clock-history", SupervisorOrAdmin),
            new("Account", "My Account", "/Auth/Account", "bi-person-circle")
        ])
    ];
}
