using EMServices.Api.Services.Today;

namespace EMServices.Api.Models.Insights;

public sealed record InsightsTaskRecord(
    int TaskId,
    DateOnly Date,
    string OfficerName,
    TaskCategory Category,
    int Units,
    bool IsCompleted,
    DateOnly? CompletionDate);
