using System.Text.Json.Serialization;

namespace EMServices.Web.Models.OpsCentre;

public sealed class OpsAlertDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("block")]
    public string Block { get; init; } = string.Empty;

    [JsonPropertyName("level")]
    public string Level { get; init; } = string.Empty;

    [JsonPropertyName("priority")]
    public string Priority { get; init; } = string.Empty;

    [JsonPropertyName("isSafety")]
    public bool IsSafety { get; init; }

    [JsonPropertyName("raisedBy")]
    public string RaisedBy { get; init; } = string.Empty;

    [JsonPropertyName("raisedAt")]
    public DateTimeOffset RaisedAt { get; init; }

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("taskId")]
    public int? TaskId { get; init; }

    [JsonPropertyName("dismissedAt")]
    public DateTimeOffset? DismissedAt { get; init; }

    [JsonPropertyName("isPossibleDuplicate")]
    public bool IsPossibleDuplicate { get; init; }

    public string TaskCategory => IsSafety
        ? "Safety"
        : Priority is "Critical" or "High"
            ? "Resident Urgent"
            : "Maintenance";
}

public sealed class OpsAlertListResponse
{
    [JsonPropertyName("items")]
    public IReadOnlyList<OpsAlertDto> Items { get; init; } = [];

    [JsonPropertyName("skip")]
    public int Skip { get; init; }

    [JsonPropertyName("take")]
    public int Take { get; init; }

    [JsonPropertyName("hasMore")]
    public bool HasMore { get; init; }
}

public sealed class OfficerBoardItemDto
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("initials")]
    public string Initials { get; init; } = string.Empty;

    [JsonPropertyName("currentFocus")]
    public string CurrentFocus { get; init; } = string.Empty;

    [JsonPropertyName("workStatus")]
    public string WorkStatus { get; init; } = "Available";

    [JsonPropertyName("duty")]
    public string Duty { get; init; } = "On duty";

    [JsonPropertyName("loadTodayHours")]
    public double LoadTodayHours { get; init; }

    [JsonPropertyName("capacityHours")]
    public double CapacityHours { get; init; } = 8;
}

public sealed class ConvertAlertRequest
{
    [JsonPropertyName("dueDate")]
    public DateOnly DueDate { get; init; }

    [JsonPropertyName("effortHours")]
    public double EffortHours { get; init; }

    [JsonPropertyName("assigneeId")]
    public string? AssigneeId { get; init; }

    [JsonPropertyName("confirmOnLeave")]
    public bool ConfirmOnLeave { get; init; }
}

public sealed class ConvertAlertResponse
{
    [JsonPropertyName("alert")]
    public OpsAlertDto Alert { get; init; } = new();

    [JsonPropertyName("taskId")]
    public int? TaskId { get; init; }

    [JsonPropertyName("isConverted")]
    public bool IsConverted { get; init; }

    [JsonPropertyName("warning")]
    public string? Warning { get; init; }
}

public sealed class OpsAlertErrorResponse
{
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("errors")]
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }
}

public sealed class OpsCentrePageState
{
    public IReadOnlyList<OpsAlertDto> Alerts { get; init; } = [];
    public IReadOnlyList<OfficerBoardItemDto> Officers { get; init; } = [];
    public bool HasMoreAlerts { get; init; }
    public string TodayLabel { get; init; } = string.Empty;
    public bool IsSupervisor { get; init; }
    public bool LoadFailed { get; init; }
    public string? ErrorMessage { get; init; }
}
