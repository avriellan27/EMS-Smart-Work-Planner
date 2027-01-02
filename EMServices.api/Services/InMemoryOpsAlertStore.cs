using EMServices.Api.Models;
using EMServices.Api.Models.Entities;

namespace EMServices.Api.Services;

// Replaced by the group's persistent OpsAlert store.
public sealed class InMemoryOpsAlertStore : IOpsAlertStore
{
    private readonly object _sync = new();
    private readonly List<OpsAlert> _alerts;
    private int _nextId;

    public InMemoryOpsAlertStore(TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        _alerts =
        [
            new(1, "Fire door closer failed", "Blk 203 Level 5", "Fire safety", OpsAlertPriority.Critical, true, "Wei Ling", now.AddMinutes(-8)),
            new(2, "Water leak in corridor", "Blk 390 Level 4", "Plumbing", OpsAlertPriority.High, false, "Hafiz", now.AddMinutes(-15)),
            new(3, "Loose handrail at staircase", "Blk 208 Level 2", "Resident safety", OpsAlertPriority.High, true, "Wei Ling", now.AddMinutes(-23)),
            new(4, "Lift lobby light out", "Blk 201 Level 1", "Electrical", OpsAlertPriority.Medium, false, "Hafiz", now.AddMinutes(-38)),
            new(5, "Blocked refuse chute", "Blk 212 Level 7", "Estate services", OpsAlertPriority.Medium, false, "Wei Ling", now.AddMinutes(-51)),
            new(6, "Damaged planter edging", "Blk 225 Courtyard", "Grounds", OpsAlertPriority.Low, false, "Hafiz", now.AddMinutes(-66))
        ];
        _nextId = _alerts.Max(alert => alert.Id) + 1;
    }

    public IReadOnlyList<OpsAlert> GetAll()
    {
        lock (_sync)
        {
            return _alerts.ToArray();
        }
    }

    public OpsAlert? Find(int id)
    {
        lock (_sync)
        {
            return _alerts.FirstOrDefault(alert => alert.Id == id);
        }
    }

    public OpsAlert Add(OpsAlert alert)
    {
        lock (_sync)
        {
            var savedAlert = alert with { Id = _nextId++ };
            _alerts.Add(savedAlert);
            return savedAlert;
        }
    }

    public void Replace(OpsAlert alert)
    {
        lock (_sync)
        {
            var index = _alerts.FindIndex(existing => existing.Id == alert.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Ops alert {alert.Id} was not found.");
            }

            _alerts[index] = alert;
        }
    }
}
