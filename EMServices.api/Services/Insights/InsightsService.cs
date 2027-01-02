using System.Data.Common;
using System.Globalization;
using EMServices.Api.Dtos.Accounts;
using EMServices.Api.Dtos.Insights;
using EMServices.Api.Models.Entities;
using EMServices.Api.Models.Insights;
using EMServices.Api.Services.Accounts;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services.Insights;

public sealed class InsightsService(
    AccountService accountService,
    IInsightsDataSource dataSource,
    IInsightsSuggestionStore suggestionStore,
    TimeProvider timeProvider)
{
    public const long WorkloadThresholdUnits = 2800;

    private static readonly TimeZoneInfo SingaporeTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Singapore");

    public async Task<InsightsResult<InsightsSummaryDto>> GetSummaryAsync(
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<InsightsSummaryDto>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        var totalUnits = context.Records.Sum(record => (long)record.Record.Units);
        var completedTasks = context.Records.Where(record => IsCompletedInRange(record.Record, context.Scope.Range)).ToArray();
        var completionRate = CalculateRate(completedTasks.Length, context.Records.Count);
        var categories = BuildSummaryCategories(context.Records);
        var dailyTotals = context.Records
            .GroupBy(record => record.Record.Date)
            .OrderBy(group => group.Key)
            .Select(group => new InsightsDailyTotalDto(group.Key, group.Sum(record => (long)record.Record.Units)))
            .ToArray();

        return InsightsResult<InsightsSummaryDto>.Success(new InsightsSummaryDto(
            context.Scope.Range.From,
            context.Scope.Range.To,
            context.Scope.SelectedOfficer?.Id,
            context.Scope.SelectedOfficer?.Name,
            totalUnits,
            context.Records.Count,
            completedTasks.Length,
            completedTasks.Sum(record => (long)record.Record.Units),
            completionRate,
            categories,
            dailyTotals));
    }

    public async Task<InsightsResult<InsightsCategoriesDto>> GetCategoriesAsync(
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<InsightsCategoriesDto>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        return InsightsResult<InsightsCategoriesDto>.Success(new InsightsCategoriesDto(
            context.Scope.Range.From,
            context.Scope.Range.To,
            context.Scope.SelectedOfficer?.Id,
            BuildCategories(context.Records, context.Scope.Range)));
    }

    public async Task<InsightsResult<InsightsWorkloadDto>> GetWorkloadAsync(
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<InsightsWorkloadDto>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        var officers = context.Scope.SelectedOfficer is null
            ? context.Scope.Officers
            : [context.Scope.SelectedOfficer];
        var workloads = officers.Select(officer =>
        {
            var tasks = context.Records.Where(record => record.Officer.Id == officer.Id).ToArray();
            var units = tasks.Sum(record => (long)record.Record.Units);
            var completedTasks = tasks.Count(record => IsCompletedInRange(record.Record, context.Scope.Range));
            return new InsightsOfficerWorkloadDto(
                officer.Id,
                officer.Name,
                units,
                tasks.Length,
                completedTasks,
                CalculateRate(completedTasks, tasks.Length),
                units >= WorkloadThresholdUnits);
        }).ToArray();

        return InsightsResult<InsightsWorkloadDto>.Success(new InsightsWorkloadDto(
            context.Scope.Range.From,
            context.Scope.Range.To,
            WorkloadThresholdUnits,
            workloads));
    }

    public async Task<InsightsResult<InsightsSuggestionsDto>> GetSuggestionsAsync(
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<InsightsSuggestionsDto>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        try
        {
            var suggestions = BuildSuggestions(context);
            var scopeKey = BuildScopeKey(context.Scope);
            return InsightsResult<InsightsSuggestionsDto>.Success(new InsightsSuggestionsDto(
                context.Scope.Range.From,
                context.Scope.Range.To,
                context.Scope.SelectedOfficer?.Id,
                suggestions.Select(suggestion => suggestion with
                {
                    IsEnabled = suggestionStore.IsEnabled(scopeKey, suggestion.Id)
                }).ToArray()));
        }
        catch (InsightsSuggestionStoreException exception)
        {
            return InsightsResult<InsightsSuggestionsDto>.Failure(503, exception.Message);
        }
    }

    public async Task<InsightsResult<InsightsSuggestionToggleDto>> ToggleSuggestionAsync(
        string id,
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<InsightsSuggestionToggleDto>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        var suggestion = BuildSuggestions(context).FirstOrDefault(item =>
            string.Equals(item.Id, id, StringComparison.Ordinal));
        if (suggestion is null)
        {
            return InsightsResult<InsightsSuggestionToggleDto>.Failure(404, "The suggestion was not found in this report scope.");
        }

        try
        {
            return InsightsResult<InsightsSuggestionToggleDto>.Success(new InsightsSuggestionToggleDto(
                id,
                suggestionStore.Toggle(BuildScopeKey(context.Scope), id)));
        }
        catch (InsightsSuggestionStoreException exception)
        {
            return InsightsResult<InsightsSuggestionToggleDto>.Failure(503, exception.Message);
        }
    }

    public async Task<InsightsResult<IReadOnlyList<InsightsExportRow>>> GetExportRowsAsync(
        DateOnly? from,
        DateOnly? to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        var prepared = await PrepareAsync(from, to, officerId, cancellationToken);
        if (!prepared.Succeeded)
        {
            return InsightsResult<IReadOnlyList<InsightsExportRow>>.Failure(prepared.StatusCode, prepared.ErrorDetail!);
        }

        var context = prepared.Value!;
        var rows = context.Records
            .GroupBy(record => new
            {
                record.Record.Date,
                record.Officer.Id,
                record.Officer.Name,
                record.Record.Category
            })
            .OrderBy(group => group.Key.Date)
            .ThenBy(group => group.Key.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key.Category)
            .Select(group => new InsightsExportRow(
                group.Key.Date,
                group.Key.Id,
                group.Key.Name,
                group.Key.Category.ToString(),
                group.Count(),
                group.Sum(record => (long)record.Record.Units),
                group.Count(record => IsCompletedInRange(record.Record, context.Scope.Range)),
                group.Where(record => IsCompletedInRange(record.Record, context.Scope.Range))
                    .Sum(record => (long)record.Record.Units),
                CalculateRate(
                    group.Count(record => IsCompletedInRange(record.Record, context.Scope.Range)),
                    group.Count())))
            .ToArray();

        return InsightsResult<IReadOnlyList<InsightsExportRow>>.Success(rows);
    }

    private async Task<InsightsResult<ReportContext>> PrepareAsync(
        DateOnly? requestedFrom,
        DateOnly? requestedTo,
        int? officerId,
        CancellationToken cancellationToken)
    {
        var today = GetSingaporeToday();
        var to = requestedTo ?? today;
        var from = requestedFrom ?? to.AddDays(-29);
        if (from > to)
        {
            return InsightsResult<ReportContext>.Failure(400, "The from date must be on or before the to date.");
        }

        AccountDto[] officers;
        try
        {
            officers = accountService.All()
                .Where(account => account.Role == Roles.Officer)
                .OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (DbException)
        {
            return InsightsResult<ReportContext>.Failure(503, "The officer directory is unavailable.");
        }

        AccountDto? selectedOfficer = null;
        if (officerId is int requestedOfficerId)
        {
            selectedOfficer = officers.FirstOrDefault(account => account.Id == requestedOfficerId);
            if (selectedOfficer is null)
            {
                return InsightsResult<ReportContext>.Failure(400, "The officer ID must identify an Officer account.");
            }
        }

        var range = new InsightsDateRange(from, to);
        var scope = new InsightsScope(range, officers, selectedOfficer);
        IReadOnlyList<InsightsTaskRecord> records;
        try
        {
            records = await dataSource.GetRecordsAsync(from, to, cancellationToken);
        }
        catch (InsightsDataSourceException exception)
        {
            return InsightsResult<ReportContext>.Failure(503, exception.Message);
        }

        var officersByName = officers.ToDictionary(account => account.Name, StringComparer.OrdinalIgnoreCase);
        var resolvedRecords = new List<ResolvedInsightsTask>();
        foreach (var record in records)
        {
            if (record.Units < 0 || !Enum.IsDefined(typeof(TaskCategory), record.Category) ||
                (record.IsCompleted && record.CompletionDate is null) ||
                (!record.IsCompleted && record.CompletionDate is not null))
            {
                return InsightsResult<ReportContext>.Failure(503, "The Insights data source returned an invalid task record.");
            }

            if (record.Date < from || record.Date > to ||
                !officersByName.TryGetValue(record.OfficerName, out var recordOfficer) ||
                (selectedOfficer is not null && selectedOfficer.Id != recordOfficer.Id))
            {
                continue;
            }

            resolvedRecords.Add(new ResolvedInsightsTask(recordOfficer, record));
        }

        return InsightsResult<ReportContext>.Success(new ReportContext(scope, resolvedRecords));
    }

    private static IReadOnlyList<InsightsSummaryCategoryDto> BuildSummaryCategories(IReadOnlyList<ResolvedInsightsTask> records) =>
        Enum.GetValues<TaskCategory>()
            .Select(category =>
            {
                var categoryRecords = records.Where(record => record.Record.Category == category).ToArray();
                return new InsightsSummaryCategoryDto(
                    category.ToString(),
                    categoryRecords.Sum(record => (long)record.Record.Units),
                    categoryRecords.Length);
            })
            .ToArray();

    private static IReadOnlyList<InsightsCategoryDto> BuildCategories(
        IReadOnlyList<ResolvedInsightsTask> records,
        InsightsDateRange range)
    {
        var totalUnits = records.Sum(record => (long)record.Record.Units);
        return Enum.GetValues<TaskCategory>()
            .Select(category =>
            {
                var categoryRecords = records.Where(record => record.Record.Category == category).ToArray();
                var units = categoryRecords.Sum(record => (long)record.Record.Units);
                var completed = categoryRecords.Where(record => IsCompletedInRange(record.Record, range)).ToArray();
                var completedUnits = completed.Sum(record => (long)record.Record.Units);
                var completionRate = units == 0 ? 0 : decimal.Round(completedUnits * 100m / units, 2);
                var share = totalUnits == 0 ? 0 : decimal.Round(units * 100m / totalUnits, 2);
                return new InsightsCategoryDto(category.ToString(), units, categoryRecords.Length, completed.Length, completedUnits, completionRate, share);
            })
            .ToArray();
    }

    private static IReadOnlyList<InsightsSuggestionDto> BuildSuggestions(ReportContext context)
    {
        if (context.Records.Count == 0)
        {
            return [new("no-activity", "Sample: No work in this period", "Sample/advisory result: there are no task records in the selected date and officer scope.", true, null)];
        }

        var suggestions = new List<InsightsSuggestionDto>();
        var officerTotals = context.Scope.Officers.Select(officer => context.Records
            .Where(record => record.Officer.Id == officer.Id)
            .Sum(record => (long)record.Record.Units));
        if (officerTotals.Any(units => units >= WorkloadThresholdUnits))
        {
            suggestions.Add(new(
                "review-high-workload",
                "Sample: Review high workload",
                "Sample/advisory: at least one officer is at or above the 2,800-unit workload threshold.",
                true,
                null));
        }

        if (context.Records.Any(record => record.Record.Category == TaskCategory.Safety))
        {
            suggestions.Add(new(
                "review-safety-work",
                "Sample: Review safety work",
                "Sample/advisory: Safety-category tasks appear in this report period.",
                true,
                TaskCategory.Safety.ToString()));
        }

        if (suggestions.Count == 0)
        {
            suggestions.Add(new(
                "review-workload",
                "Sample: Review workload distribution",
                "Sample/advisory: review the selected task totals with the team.",
                true,
                null));
        }

        return suggestions;
    }

    private static bool IsCompletedInRange(InsightsTaskRecord record, InsightsDateRange range) =>
        record.IsCompleted && record.CompletionDate is DateOnly completionDate &&
        completionDate >= range.From && completionDate <= range.To;

    private static decimal CalculateRate(int completedCount, int taskCount) =>
        taskCount == 0 ? 0 : decimal.Round(completedCount * 100m / taskCount, 2);

    private DateOnly GetSingaporeToday()
    {
        var singaporeNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
        return DateOnly.FromDateTime(singaporeNow.DateTime);
    }

    private static string BuildScopeKey(InsightsScope scope) => string.Create(
        CultureInfo.InvariantCulture,
        $"{scope.Range.From:yyyy-MM-dd}:{scope.Range.To:yyyy-MM-dd}:{scope.SelectedOfficer?.Id.ToString(CultureInfo.InvariantCulture) ?? "all"}");

    private sealed record InsightsDateRange(DateOnly From, DateOnly To);
    private sealed record InsightsScope(
        InsightsDateRange Range,
        IReadOnlyList<AccountDto> Officers,
        AccountDto? SelectedOfficer);
    private sealed record ResolvedInsightsTask(AccountDto Officer, InsightsTaskRecord Record);
    private sealed record ReportContext(InsightsScope Scope, IReadOnlyList<ResolvedInsightsTask> Records);
}

public sealed record InsightsResult<T>(T? Value, int StatusCode, string? ErrorDetail)
{
    public bool Succeeded => StatusCode == 200;

    public static InsightsResult<T> Success(T value) => new(value, 200, null);
    public static InsightsResult<T> Failure(int statusCode, string errorDetail) => new(default, statusCode, errorDetail);
}
