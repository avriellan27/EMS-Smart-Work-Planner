namespace EMServices.web.Navigation;

public sealed record NavMenuItem(string Key, string Label, string Page, string Icon);

public sealed record NavMenuGroup(string Title, IReadOnlyList<NavMenuItem> Items);

public static class NavMenu
{
    public static IReadOnlyList<NavMenuGroup> Groups { get; } =
    [
        new("DAILY OPS",
        [
            new("Today", "Today", "/Today/Index", "bi-calendar-day"),
            new("Planner", "Planner", "/Planner/Index", "bi-calendar-week"),
            new("Tasks", "My Tasks", "/Tasks/Index", "bi-check2-square"),
            new("WeekView", "Week View", "/WeekView/Index", "bi-calendar3-week")
        ]),
        new("COLLABORATION",
        [
            new("Buddy", "Buddy", "/Buddy/Index", "bi-people") ,
            new("OpsCentre", "Ops Centre", "/OpsCentre/Index", "bi-building-gear")
        ]),
        new("SYSTEM",
        [
            new("Insights", "Insights", "/Insights/Index", "bi-graph-up-arrow")
        ]),
        new("ACCOUNT",
        [
            new("Notifications", "Notifications", "/Notifications/Index", "bi-bell"),
            new("ActivityLog", "Activity Log", "/ActivityLog/Index", "bi-clock-history")
        ])
    ];
}
