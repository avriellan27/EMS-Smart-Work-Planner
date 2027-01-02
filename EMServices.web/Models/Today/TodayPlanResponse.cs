using System.Text.Json.Serialization;

namespace EMServices.Web.Models.Today;

public sealed class TodayPlanResponse
{
    [JsonPropertyName("date")]
    public string Date { get; init; } = string.Empty;

    [JsonPropertyName("items")]
    public IReadOnlyList<PlannedTaskDto> Items { get; init; } = [];

    [JsonPropertyName("overflowItems")]
    public IReadOnlyList<OverflowTaskDto> OverflowItems { get; init; } = [];

    [JsonPropertyName("lunchStart")]
    public string LunchStart { get; init; } = string.Empty;

    [JsonPropertyName("lunchEnd")]
    public string LunchEnd { get; init; } = string.Empty;

    [JsonPropertyName("plannedHours")]
    public double PlannedHours { get; init; }

    [JsonPropertyName("freeBufferHours")]
    public double FreeBufferHours { get; init; }

    [JsonPropertyName("capacityHours")]
    public double CapacityHours { get; init; }

    [JsonPropertyName("isOverloaded")]
    public bool IsOverloaded { get; init; }

    [JsonPropertyName("isReordered")]
    public bool IsReordered { get; init; }
}

public sealed class PlannedTaskDto
{
    [JsonPropertyName("rank")]
    public int Rank { get; init; }

    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("block")]
    public string Block { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("priority")]
    public string Priority { get; init; } = string.Empty;

    [JsonPropertyName("start")]
    public string Start { get; init; } = string.Empty;

    [JsonPropertyName("end")]
    public string End { get; init; } = string.Empty;

    [JsonPropertyName("effortHours")]
    public double EffortHours { get; init; }

    [JsonPropertyName("reason")]
    public string Reason { get; init; } = string.Empty;

    [JsonPropertyName("isOverdue")]
    public bool IsOverdue { get; init; }
}

public sealed class OverflowTaskDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("block")]
    public string Block { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("priority")]
    public string Priority { get; init; } = string.Empty;

    [JsonPropertyName("effortHours")]
    public double EffortHours { get; init; }
}