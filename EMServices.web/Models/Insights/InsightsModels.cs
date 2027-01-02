using System.Net;
using System.Text.Json.Serialization;

namespace EMServices.Web.Models.Insights;

public sealed record InsightsSummaryModel(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    string? OfficerName,
    long TotalUnits,
    int TaskCount,
    int CompletedTaskCount,
    long CompletedUnits,
    decimal CompletionRate,
    IReadOnlyList<InsightsSummaryCategoryModel> Categories,
    IReadOnlyList<InsightsDailyTotalModel> DailyTotals);

public sealed record InsightsSummaryCategoryModel(string Category, long Units, int TaskCount);

public sealed record InsightsCategoriesModel(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    IReadOnlyList<InsightsCategoryModel> Categories);

public sealed record InsightsCategoryModel(
    string Category,
    long Units,
    int TaskCount,
    int CompletedTaskCount,
    long CompletedUnits,
    decimal CompletionRate,
    decimal SharePercent);

public sealed record InsightsDailyTotalModel(DateOnly Date, long Units);

public sealed record InsightsWorkloadModel(
    DateOnly From,
    DateOnly To,
    long ThresholdUnits,
    IReadOnlyList<InsightsOfficerWorkloadModel> Officers);

public sealed record InsightsOfficerWorkloadModel(
    int OfficerId,
    string OfficerName,
    long Units,
    int TaskCount,
    int CompletedTaskCount,
    decimal CompletionRate,
    bool IsFlagged);

public sealed record InsightsSuggestionsModel(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    IReadOnlyList<InsightsSuggestionModel> Items);

public sealed record InsightsSuggestionModel(
    string Id,
    string Title,
    string Detail,
    bool IsEnabled,
    string? Category);

public sealed record InsightsSuggestionToggleModel(string Id, bool IsEnabled);

public sealed record InsightsExportFile(byte[] Content, string ContentType, string FileName);

public sealed record InsightsApiProblem(
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("detail")] string? Detail);

public sealed class InsightsApiException(HttpStatusCode statusCode, string message)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
