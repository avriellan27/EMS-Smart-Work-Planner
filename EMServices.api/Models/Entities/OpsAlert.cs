namespace EMServices.Api.Models.Entities;

public sealed record OpsAlert(
    int Id,
    string Title,
    string Block,
    string Level,
    OpsAlertPriority Priority,
    bool IsSafety,
    string RaisedBy,
    DateTimeOffset RaisedAt,
    OpsAlertStatus Status = OpsAlertStatus.New,
    int? TaskId = null,
    DateTimeOffset? DismissedAt = null);
