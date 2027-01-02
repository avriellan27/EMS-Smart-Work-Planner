using EMServices.Api.Data;
using EMServices.Api.Models;
using EMServices.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EMServices.Api.Services;

public sealed class EfOpsAlertStore : IOpsAlertStore
{
    private readonly EmsDbContext _db;
    private readonly TimeProvider _timeProvider;

    public EfOpsAlertStore(EmsDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
        if (!_db.OpsAlerts.Any())
        {
            var now = _timeProvider.GetUtcNow();
            _db.OpsAlerts.AddRange(
                new OpsAlert(0, "Fire door closer failed", "Blk 203 Level 5", "Fire safety", OpsAlertPriority.Critical, true, "Wei Ling", now.AddMinutes(-8)),
                new OpsAlert(0, "Water leak in corridor", "Blk 390 Level 4", "Plumbing", OpsAlertPriority.High, false, "Hafiz", now.AddMinutes(-15)),
                new OpsAlert(0, "Loose handrail at staircase", "Blk 208 Level 2", "Resident safety", OpsAlertPriority.High, true, "Wei Ling", now.AddMinutes(-23)),
                new OpsAlert(0, "Lift lobby light out", "Blk 201 Level 1", "Electrical", OpsAlertPriority.Medium, false, "Hafiz", now.AddMinutes(-38)),
                new OpsAlert(0, "Blocked refuse chute", "Blk 212 Level 7", "Estate services", OpsAlertPriority.Medium, false, "Wei Ling", now.AddMinutes(-51)),
                new OpsAlert(0, "Damaged planter edging", "Blk 225 Courtyard", "Grounds", OpsAlertPriority.Low, false, "Hafiz", now.AddMinutes(-66)));
            _db.SaveChanges();
        }
    }

    public IReadOnlyList<OpsAlert> GetAll() => _db.OpsAlerts.AsNoTracking().ToArray();

    public OpsAlert? Find(int id) => _db.OpsAlerts.Find(id);

    public OpsAlert Add(OpsAlert alert)
    {
        var savedAlert = alert with
        {
            Id = 0,
            RaisedAt = alert.RaisedAt == default ? _timeProvider.GetUtcNow() : alert.RaisedAt
        };
        _db.OpsAlerts.Add(savedAlert);
        _db.SaveChanges();
        return savedAlert;
    }

    public void Replace(OpsAlert alert)
    {
        var existing = _db.OpsAlerts.Find(alert.Id);
        if (existing is null)
        {
            throw new KeyNotFoundException($"Ops alert {alert.Id} was not found.");
        }

        _db.Entry(existing).CurrentValues.SetValues(alert);
        _db.SaveChanges();
    }
}
