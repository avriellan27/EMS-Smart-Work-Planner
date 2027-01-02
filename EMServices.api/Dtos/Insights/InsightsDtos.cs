namespace EMServices.Api.Dtos.Insights;

public sealed record InsightsSummaryDto(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    string? OfficerName,
    long TotalUnits,
    int TaskCount,
    int CompletedTaskCount,
    long CompletedUnits,
    decimal CompletionRate,
    IReadOnlyList<InsightsSummaryCategoryDto> Categories,
    IReadOnlyList<InsightsDailyTotalDto> DailyTotals);

public sealed record InsightsSummaryCategoryDto(string Category, long Units, int TaskCount);

public sealed record InsightsCategoriesDto(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    IReadOnlyList<InsightsCategoryDto> Categories);

public sealed record InsightsCategoryDto(
    string Category,
    long Units,
    int TaskCount,
    int CompletedTaskCount,
    long CompletedUnits,
    decimal CompletionRate,
    decimal SharePercent);

public sealed record InsightsDailyTotalDto(DateOnly Date, long Units);

public sealed record InsightsWorkloadDto(
    DateOnly From,
    DateOnly To,
    long ThresholdUnits,
    IReadOnlyList<InsightsOfficerWorkloadDto> Officers);

public sealed record InsightsOfficerWorkloadDto(
    int OfficerId,
    string OfficerName,
    long Units,
    int TaskCount,
    int CompletedTaskCount,
    decimal CompletionRate,
    bool IsFlagged);

public sealed record InsightsSuggestionsDto(
    DateOnly From,
    DateOnly To,
    int? OfficerId,
    IReadOnlyList<InsightsSuggestionDto> Items);

public sealed record InsightsSuggestionDto(
    string Id,
    string Title,
    string Detail,
    bool IsEnabled,
    string? Category);

public sealed record InsightsSuggestionToggleDto(string Id, bool IsEnabled);

public sealed record InsightsExportRow(
    DateOnly Date,
    int OfficerId,
    string OfficerName,
    string Category,
    int TaskCount,
    long Units,
    int CompletedTaskCount,
    long CompletedUnits,
    decimal CompletionRate);
