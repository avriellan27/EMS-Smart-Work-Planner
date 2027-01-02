namespace EMServices.Api.Services.Today;

// TODO(Database): replace when the team database exists.
public sealed class InMemoryPlanOrderStore : IPlanOrderStore
{
    private readonly object _sync = new();
    private readonly Dictionary<(string OfficerId, DateOnly Date), int[]> _orders = new();

    public IReadOnlyList<int>? Get(string officerId, DateOnly date)
    {
        lock (_sync)
        {
            return _orders.TryGetValue((officerId, date), out var order) ? order.ToArray() : null;
        }
    }

    public void Set(string officerId, DateOnly date, IReadOnlyList<int> taskIds)
    {
        lock (_sync)
        {
            _orders[(officerId, date)] = taskIds.ToArray();
        }
    }

    public void Clear(string officerId, DateOnly date)
    {
        lock (_sync)
        {
            _orders.Remove((officerId, date));
        }
    }
}