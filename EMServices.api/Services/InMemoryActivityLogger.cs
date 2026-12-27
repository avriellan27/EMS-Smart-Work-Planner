namespace EMServices.Api.Services;

public sealed record ActivityLogEntry(string Actor, string Action, int AlertId, int? TaskId, DateTimeOffset CreatedAt);

// Replaced by the group's shared Activity Log feature.
public sealed class InMemoryActivityLogger(TimeProvider timeProvider) : IActivityLogger
{
    private readonly List<ActivityLogEntry> _entries = [];
    private readonly object _sync = new();

    public IReadOnlyList<ActivityLogEntry> GetEntries()
    {
        lock (_sync)
        {
            return _entries.ToArray();
        }
    }

    public void Write(string actor, string action, int alertId, int? taskId = null)
    {
        lock (_sync)
        {
            _entries.Add(new ActivityLogEntry(actor, action, alertId, taskId, timeProvider.GetUtcNow()));
        }
    }
}
