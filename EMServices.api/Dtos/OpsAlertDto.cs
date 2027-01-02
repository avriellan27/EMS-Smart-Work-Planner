using EMServices.Api.Models;
using EMServices.Api.Models.Entities;

namespace EMServices.Api.Dtos;

public sealed record OpsAlertDto(
    int Id,
    string Title,
    string Block,
    string Level,
    string Priority,
    bool IsSafety,
    string RaisedBy,
    DateTimeOffset RaisedAt,
    string Status,
    int? TaskId,
    DateTimeOffset? DismissedAt,
    bool IsPossibleDuplicate)
{
    public static OpsAlertDto FromAlert(OpsAlert alert, bool isPossibleDuplicate) => new(
        alert.Id,
        alert.Title,
        alert.Block,
        alert.Level,
        alert.Priority.ToString(),
        alert.IsSafety,
        alert.RaisedBy,
        alert.RaisedAt,
        alert.Status.ToString(),
        alert.TaskId,
        alert.DismissedAt,
        isPossibleDuplicate);
}
