using System.Text;
using EMServices.Api.Controllers;
using EMServices.Api.Data;
using EMServices.Api.Dtos.Insights;
using EMServices.Api.Models.Entities;
using EMServices.Api.Models.Insights;
using EMServices.Api.Services.Accounts;
using EMServices.Api.Services.Insights;
using EMServices.Api.Services.Today;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EMServices.tests.Insights;

public sealed class InsightsServiceTests
{
    private static readonly DateOnly Today = new(2027, 1, 2);
    private static readonly DateTimeOffset Now = new(2027, 1, 2, 4, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Summary_AppliesInclusiveDateAndOfficerFiltersAndReturnsAllCategories()
    {
        using var context = CreateContext(
        [
            Record(1, Today.AddDays(-1), "Ashton", TaskCategory.Safety, 1000),
            Record(2, Today, "Ashton", TaskCategory.Maintenance, 500),
            Record(3, Today, "Weile", TaskCategory.ResidentUrgent, 500),
            Record(4, Today.AddDays(1), "Ashton", TaskCategory.Safety, 900)
        ]);

        var result = await context.Service.GetSummaryAsync(Today.AddDays(-1), Today, context.Accounts.FindByName("Ashton")!.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(1500, result.Value!.TotalUnits);
        Assert.Equal(2, result.Value.TaskCount);
        Assert.Equal("Ashton", result.Value.OfficerName);
        Assert.Equal(["Safety", "ResidentUrgent", "Maintenance"], result.Value.Categories.Select(category => category.Category));
        Assert.Equal(1000, result.Value.Categories[0].Units);
        Assert.Equal(500, result.Value.Categories[2].Units);
        Assert.Equal([Today.AddDays(-1), Today], result.Value.DailyTotals.Select(total => total.Date));
    }

    [Fact]
    public async Task Summary_DefaultsToThirtySingaporeCalendarDaysThroughToday()
    {
        using var context = CreateContext(
        [
            Record(1, Today.AddDays(-30), "Ashton", TaskCategory.Safety, 1),
            Record(2, Today.AddDays(-29), "Ashton", TaskCategory.Safety, 2),
            Record(3, Today, "Ashton", TaskCategory.Safety, 3),
            Record(4, Today.AddDays(1), "Ashton", TaskCategory.Safety, 4)
        ]);

        var result = await context.Service.GetSummaryAsync(null, null, null);

        Assert.True(result.Succeeded);
        Assert.Equal(Today.AddDays(-29), result.Value!.From);
        Assert.Equal(Today, result.Value.To);
        Assert.Equal(5, result.Value.TotalUnits);
        Assert.Equal(2, result.Value.TaskCount);
    }

    [Fact]
    public async Task Summary_CountsCompletedTasksOnlyWhenCompletionDateIsInsideInclusiveRange()
    {
        using var context = CreateContext(
        [
            Record(1, Today.AddDays(-1), "Ashton", TaskCategory.Safety, 100, true, Today.AddDays(-1)),
            Record(2, Today, "Ashton", TaskCategory.Maintenance, 300, true, Today),
            Record(3, Today, "Ashton", TaskCategory.ResidentUrgent, 200, true, Today.AddDays(-2)),
            Record(4, Today, "Ashton", TaskCategory.Safety, 400, false),
            Record(5, Today.AddDays(1), "Ashton", TaskCategory.Safety, 500, true, Today)
        ]);

        var result = await context.Service.GetSummaryAsync(Today.AddDays(-1), Today, null);

        Assert.True(result.Succeeded);
        Assert.Equal(4, result.Value!.TaskCount);
        Assert.Equal(2, result.Value.CompletedTaskCount);
        Assert.Equal(400, result.Value.CompletedUnits);
        Assert.Equal(50m, result.Value.CompletionRate);
    }

    [Fact]
    public async Task Summary_ZeroTasksHasZeroCompletionRate()
    {
        using var context = CreateContext([]);

        var result = await context.Service.GetSummaryAsync(Today, Today, null);

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.Value!.TaskCount);
        Assert.Equal(0, result.Value.CompletedTaskCount);
        Assert.Equal(0, result.Value.CompletedUnits);
        Assert.Equal(0, result.Value.CompletionRate);
    }

    [Fact]
    public async Task Summary_CompletionMetricsRespectOfficerFilter()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 100, true, Today),
            Record(2, Today, "Weile", TaskCategory.Maintenance, 300, true, Today),
            Record(3, Today, "Weile", TaskCategory.ResidentUrgent, 200, true, Today.AddDays(1))
        ]);
        var weileId = context.Accounts.FindByName("Weile")!.Id;

        var result = await context.Service.GetSummaryAsync(Today, Today, weileId);

        Assert.True(result.Succeeded);
        Assert.Equal(weileId, result.Value!.OfficerId);
        Assert.Equal("Weile", result.Value.OfficerName);
        Assert.Equal(2, result.Value.TaskCount);
        Assert.Equal(1, result.Value.CompletedTaskCount);
        Assert.Equal(300, result.Value.CompletedUnits);
        Assert.Equal(50m, result.Value.CompletionRate);
    }

    [Fact]
    public async Task Categories_PercentageUsesFullReportUnitsAndIncludesCompletionMetrics()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 300, true, Today),
            Record(2, Today, "Weile", TaskCategory.Maintenance, 700, false)
        ]);

        var result = await context.Service.GetCategoriesAsync(Today, Today, null);

        Assert.True(result.Succeeded);
        var safety = result.Value!.Categories.Single(category => category.Category == "Safety");
        var maintenance = result.Value.Categories.Single(category => category.Category == "Maintenance");
        Assert.Equal(30m, safety.SharePercent);
        Assert.Equal(70m, maintenance.SharePercent);
        Assert.Equal(1, safety.CompletedTaskCount);
        Assert.Equal(300, safety.CompletedUnits);
        Assert.Equal(100m, safety.CompletionRate);
        Assert.Equal(0, maintenance.CompletedTaskCount);
        Assert.Equal(0, maintenance.CompletedUnits);
        Assert.Equal(0, maintenance.CompletionRate);
    }

    [Fact]
    public async Task Categories_EmptyScopeReturnsExactlyThreeZeroBuckets()
    {
        using var context = CreateContext([]);

        var result = await context.Service.GetCategoriesAsync(Today, Today, null);

        Assert.True(result.Succeeded);
        Assert.Equal(["Safety", "ResidentUrgent", "Maintenance"], result.Value!.Categories.Select(category => category.Category));
        Assert.All(result.Value.Categories, category =>
        {
            Assert.Equal(0, category.Units);
            Assert.Equal(0, category.TaskCount);
            Assert.Equal(0, category.CompletedTaskCount);
            Assert.Equal(0, category.CompletedUnits);
            Assert.Equal(0, category.CompletionRate);
            Assert.Equal(0, category.SharePercent);
        });
        Assert.DoesNotContain(result.Value.Categories, category => category.Category == "Long-term");
    }

    [Fact]
    public async Task Workload_FlagsExactly2800AndReturnsZeroUnitOfficers()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 2800),
            Record(2, Today, "Weile", TaskCategory.Maintenance, 2799)
        ]);

        var result = await context.Service.GetWorkloadAsync(Today, Today, null);

        Assert.True(result.Succeeded);
        Assert.Equal(2800, result.Value!.ThresholdUnits);
        var ashton = result.Value.Officers.Single(officer => officer.OfficerName == "Ashton");
        var weile = result.Value.Officers.Single(officer => officer.OfficerName == "Weile");
        Assert.Equal(2800, ashton.Units);
        Assert.Equal(0, ashton.CompletedTaskCount);
        Assert.Equal(0, ashton.CompletionRate);
        Assert.True(ashton.IsFlagged);
        Assert.Equal(2799, weile.Units);
        Assert.False(weile.IsFlagged);
        Assert.Equal(2, result.Value.Officers.Count);
    }

    [Fact]
    public async Task Workload_OneOfficerFilterReturnsOnlyThatOfficer()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 2800),
            Record(2, Today, "Weile", TaskCategory.Maintenance, 500)
        ]);

        var weileId = context.Accounts.FindByName("Weile")!.Id;
        var result = await context.Service.GetWorkloadAsync(Today, Today, weileId);

        Assert.True(result.Succeeded);
        var workload = Assert.Single(result.Value!.Officers);
        Assert.Equal(weileId, workload.OfficerId);
        Assert.Equal("Weile", workload.OfficerName);
        Assert.Equal(500, workload.Units);
    }

    [Fact]
    public async Task Workload_EmptyDataStillListsEveryOfficerWithZeroUnits()
    {
        using var context = CreateContext([]);

        var result = await context.Service.GetWorkloadAsync(Today, Today, null);

        Assert.True(result.Succeeded);
        Assert.Equal(["Ashton", "Weile"], result.Value!.Officers.Select(officer => officer.OfficerName));
        Assert.All(result.Value.Officers, officer =>
        {
            Assert.Equal(0, officer.Units);
            Assert.Equal(0, officer.TaskCount);
            Assert.False(officer.IsFlagged);
        });
    }

    [Fact]
    public async Task InvalidDateRangeAndNonOfficerIdsReturnBadRequestResults()
    {
        using var context = CreateContext([]);

        var reversedRange = await context.Service.GetSummaryAsync(Today, Today.AddDays(-1), null);
        var supervisorId = context.Accounts.FindByName("Joden")!.Id;
        var nonOfficer = await context.Service.GetWorkloadAsync(Today, Today, supervisorId);
        var unknownOfficer = await context.Service.GetCategoriesAsync(Today, Today, int.MaxValue);

        Assert.Equal(400, reversedRange.StatusCode);
        Assert.Contains("from date", reversedRange.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(400, nonOfficer.StatusCode);
        Assert.Equal(400, unknownOfficer.StatusCode);
    }

    [Fact]
    public async Task DirectApiQueryCanSelectAnotherOfficerUntilApiAuthenticationExists()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 1000),
            Record(2, Today, "Weile", TaskCategory.Maintenance, 500)
        ]);
        var weileId = context.Accounts.FindByName("Weile")!.Id;

        var result = await context.Service.GetSummaryAsync(Today, Today, weileId);

        Assert.True(result.Succeeded);
        Assert.Equal("Weile", result.Value!.OfficerName);
        Assert.Equal(500, result.Value.TotalUnits);
    }

    [Fact]
    public async Task Suggestions_ToggleValidIdAndKeepStateScopedToReport()
    {
        using var context = CreateContext(
        [Record(1, Today, "Ashton", TaskCategory.Safety, 100)]);

        var initial = await context.Service.GetSuggestionsAsync(Today, Today, context.Accounts.FindByName("Ashton")!.Id);
        var toggled = await context.Service.ToggleSuggestionAsync("review-safety-work", Today, Today, context.Accounts.FindByName("Ashton")!.Id);
        var afterToggle = await context.Service.GetSuggestionsAsync(Today, Today, context.Accounts.FindByName("Ashton")!.Id);
        var otherScope = await context.Service.GetSuggestionsAsync(Today.AddDays(-1), Today, context.Accounts.FindByName("Ashton")!.Id);

        Assert.True(initial.Succeeded);
        Assert.True(initial.Value!.Items.Single(item => item.Id == "review-safety-work").IsEnabled);
        Assert.True(toggled.Succeeded);
        Assert.False(toggled.Value!.IsEnabled);
        Assert.False(afterToggle.Value!.Items.Single(item => item.Id == "review-safety-work").IsEnabled);
        Assert.True(otherScope.Value!.Items.Single(item => item.Id == "review-safety-work").IsEnabled);
    }

    [Fact]
    public async Task Suggestions_RejectUnknownOrOutOfScopeIds()
    {
        using var context = CreateContext([]);

        var unknown = await context.Service.ToggleSuggestionAsync("review-safety-work", Today, Today, null);
        var validNoDataSuggestion = await context.Service.ToggleSuggestionAsync("no-activity", Today, Today, null);

        Assert.Equal(404, unknown.StatusCode);
        Assert.True(validNoDataSuggestion.Succeeded);
        Assert.False(validNoDataSuggestion.Value!.IsEnabled);
    }

    [Fact]
    public async Task DataSourceFailureReturnsServiceUnavailableInsteadOfEmptyData()
    {
        using var context = CreateContext([], dataSource: new ThrowingDataSource());

        var result = await context.Service.GetSummaryAsync(Today, Today, null);

        Assert.Equal(503, result.StatusCode);
        Assert.Contains("sample source", result.ErrorDetail);
    }

    [Fact]
    public async Task SuggestionStoreFailureReturnsServiceUnavailable()
    {
        using var context = CreateContext(
            [Record(1, Today, "Ashton", TaskCategory.Safety, 100)],
            suggestionStore: new ThrowingSuggestionStore());

        var suggestions = await context.Service.GetSuggestionsAsync(Today, Today, null);
        var toggle = await context.Service.ToggleSuggestionAsync("review-safety-work", Today, Today, null);

        Assert.Equal(503, suggestions.StatusCode);
        Assert.Equal(503, toggle.StatusCode);
    }

    [Fact]
    public async Task ExportCsv_ReturnsConsistentRowsAndExactHeader()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 1000),
            Record(2, Today, "Ashton", TaskCategory.Safety, 500),
            Record(3, Today, "Weile", TaskCategory.Maintenance, 300)
        ]);
        var controller = new InsightsController(context.Service);
        var ashtonId = context.Accounts.FindByName("Ashton")!.Id;

        var action = await controller.ExportCsv(Today, Today, ashtonId, CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(action);
        var csv = Encoding.UTF8.GetString(file.FileContents);
        Assert.Equal("text/csv; charset=utf-8", file.ContentType);
        Assert.Equal("insights.csv", file.FileDownloadName);
        Assert.StartsWith("date,officerId,officerName,category,taskCount,units,completedTaskCount,completedUnits,completionRate\r\n", csv);
        Assert.Contains($"\"2027-01-02\",{ashtonId},\"Ashton\",\"Safety\",2,1500,0,0,0\r\n", csv);
        Assert.DoesNotContain("Weile", csv);
        Assert.DoesNotContain("Long-term", csv);
    }

    [Fact]
    public async Task ExportCsv_EmptyDataStillReturnsHeader()
    {
        using var context = CreateContext([]);
        var controller = new InsightsController(context.Service);

        var action = await controller.ExportCsv(Today, Today, null, CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(action);
        Assert.Equal("date,officerId,officerName,category,taskCount,units,completedTaskCount,completedUnits,completionRate\r\n", Encoding.UTF8.GetString(file.FileContents));
    }

    [Fact]
    public async Task ExportCsv_TotalsReconcileWithSummaryCategoriesAndWorkloadForSameFilters()
    {
        using var context = CreateContext(
        [
            Record(1, Today, "Ashton", TaskCategory.Safety, 1000, true, Today),
            Record(2, Today, "Ashton", TaskCategory.Safety, 500, false),
            Record(3, Today, "Weile", TaskCategory.Maintenance, 700, true, Today),
            Record(4, Today.AddDays(-1), "Weile", TaskCategory.ResidentUrgent, 400, true, Today.AddDays(-1)),
            Record(5, Today.AddDays(1), "Ashton", TaskCategory.Maintenance, 800, true, Today)
        ]);
        var controller = new InsightsController(context.Service);
        var from = Today.AddDays(-1);
        var summary = (await context.Service.GetSummaryAsync(from, Today, null)).Value!;
        var categories = (await context.Service.GetCategoriesAsync(from, Today, null)).Value!;
        var workload = (await context.Service.GetWorkloadAsync(from, Today, null)).Value!;
        var file = Assert.IsType<FileContentResult>(await controller.ExportCsv(from, Today, null, CancellationToken.None));
        var lines = Encoding.UTF8.GetString(file.FileContents).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var rows = lines.Skip(1).Select(line => line.Split(',')).ToArray();
        foreach (var row in rows)
        {
            var rowTaskCount = int.Parse(row[4]);
            var expectedRate = rowTaskCount == 0 ? 0 : decimal.Round(int.Parse(row[6]) * 100m / rowTaskCount, 2);
            Assert.Equal(expectedRate, decimal.Parse(row[8], System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.Equal(summary.TaskCount, rows.Sum(row => int.Parse(row[4])));
        Assert.Equal(summary.TotalUnits, rows.Sum(row => long.Parse(row[5])));
        Assert.Equal(summary.CompletedTaskCount, rows.Sum(row => int.Parse(row[6])));
        Assert.Equal(summary.CompletedUnits, rows.Sum(row => long.Parse(row[7])));
        foreach (var category in categories.Categories)
        {
            var categoryRows = rows.Where(row => row[3].Trim('"') == category.Category).ToArray();
            Assert.Equal(category.TaskCount, categoryRows.Sum(row => int.Parse(row[4])));
            Assert.Equal(category.Units, categoryRows.Sum(row => long.Parse(row[5])));
            Assert.Equal(category.CompletedTaskCount, categoryRows.Sum(row => int.Parse(row[6])));
            Assert.Equal(category.CompletedUnits, categoryRows.Sum(row => long.Parse(row[7])));
            Assert.Equal(category.CompletionRate, category.Units == 0 ? 0 : decimal.Round(category.CompletedUnits * 100m / category.Units, 2));
        }

        Assert.Equal(summary.CompletionRate, summary.TaskCount == 0 ? 0 : decimal.Round(summary.CompletedTaskCount * 100m / summary.TaskCount, 2));
        foreach (var officer in workload.Officers)
        {
            var officerRows = rows.Where(row => int.Parse(row[1]) == officer.OfficerId).ToArray();
            Assert.Equal(officer.TaskCount, officerRows.Sum(row => int.Parse(row[4])));
            Assert.Equal(officer.Units, officerRows.Sum(row => long.Parse(row[5])));
            Assert.Equal(officer.CompletedTaskCount, officerRows.Sum(row => int.Parse(row[6])));
            Assert.Equal(officer.CompletionRate, officer.TaskCount == 0 ? 0 : decimal.Round(officer.CompletedTaskCount * 100m / officer.TaskCount, 2));
        }
    }

    [Fact]
    public async Task ExportCsv_RejectsFormulaLikeAccountNames()
    {
        using var context = CreateContext([Record(1, Today, "=Ashton", TaskCategory.Safety, 10)]);
        var ashton = context.Accounts.FindByName("Ashton")!;
        Assert.Null(context.Accounts.Update(ashton.Id, "=Ashton", Roles.Officer));
        var controller = new InsightsController(context.Service);

        var action = await controller.ExportCsv(Today, Today, ashton.Id, CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(action);
        Assert.Contains("\"'=Ashton\"", Encoding.UTF8.GetString(file.FileContents));
    }

    [Fact]
    public async Task SampleDataSource_UsesTodayTasksButDoesNotTreatHoursAsUnits()
    {
        var tasks = new[]
        {
            new PlanTask(1, "Sample task", "Block A", TaskCategory.Maintenance, TaskPriority.High, Today, Today, 8, PlanTaskStatus.Open)
        };
        var source = new SampleInsightsDataSource(new FakeTodayTaskSource(tasks), new FakeTimeProvider(Now));

        var records = await source.GetRecordsAsync(Today, Today);

        var sampleTask = Assert.Single(records);
        Assert.Equal("Ashton", sampleTask.OfficerName);
        Assert.Equal(TaskCategory.Maintenance, sampleTask.Category);
        Assert.Equal(250, sampleTask.Units);
        Assert.False(sampleTask.IsCompleted);
        Assert.Null(sampleTask.CompletionDate);
        Assert.NotEqual(8, sampleTask.Units);
    }

    [Fact]
    public async Task SampleDataSource_HasCompletionMixAndCompletionOutsideDateRange()
    {
        var source = new SampleInsightsDataSource(new FakeTodayTaskSource([]), new FakeTimeProvider(Now));

        var records = await source.GetRecordsAsync(Today.AddDays(-30), Today);

        Assert.Contains(records, record => record.IsCompleted);
        Assert.Contains(records, record => !record.IsCompleted);
        var outsideCompletion = records.Single(record => record.TaskId == 1004);
        Assert.True(outsideCompletion.IsCompleted);
        Assert.Equal(Today.AddDays(1), outsideCompletion.CompletionDate);
    }

    [Fact]
    public void InMemorySuggestionStore_TogglesAtomicallyAndDefaultsEnabled()
    {
        var store = new InMemoryInsightsSuggestionStore();
        Assert.True(store.IsEnabled("team", "suggestion"));

        Parallel.For(0, 20, _ => store.Toggle("team", "suggestion"));

        Assert.True(store.IsEnabled("team", "suggestion"));
        Assert.True(store.IsEnabled("other", "suggestion"));
        store.Toggle("team", "suggestion");
        Assert.False(store.IsEnabled("team", "suggestion"));
        Assert.True(store.IsEnabled("other", "suggestion"));
    }

    private static InsightsTaskRecord Record(
        int id,
        DateOnly date,
        string officer,
        TaskCategory category,
        int units,
        bool isCompleted = false,
        DateOnly? completionDate = null) =>
        new(id, date, officer, category, units, isCompleted, completionDate);

    private static TestContext CreateContext(
        IReadOnlyList<InsightsTaskRecord> records,
        IInsightsDataSource? dataSource = null,
        IInsightsSuggestionStore? suggestionStore = null)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var db = new EmsDbContext(new DbContextOptionsBuilder<EmsDbContext>().UseSqlite(connection).Options);
        DemoData.EnsureReady(db);
        var accounts = new AccountService(db);
        var service = new InsightsService(
            accounts,
            dataSource ?? new FakeDataSource(records),
            suggestionStore ?? new InMemoryInsightsSuggestionStore(),
            new FakeTimeProvider(Now));
        return new TestContext(connection, db, accounts, service);
    }

    private sealed class TestContext(
        SqliteConnection connection,
        EmsDbContext db,
        AccountService accounts,
        InsightsService service) : IDisposable
    {
        public AccountService Accounts { get; } = accounts;
        public InsightsService Service { get; } = service;

        public void Dispose()
        {
            db.Dispose();
            connection.Dispose();
        }
    }

    private sealed class FakeDataSource(IReadOnlyList<InsightsTaskRecord> records) : IInsightsDataSource
    {
        public Task<IReadOnlyList<InsightsTaskRecord>> GetRecordsAsync(
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<InsightsTaskRecord>>(
                records.Where(record => record.Date >= from && record.Date <= to).ToArray());
    }

    private sealed class ThrowingDataSource : IInsightsDataSource
    {
        public Task<IReadOnlyList<InsightsTaskRecord>> GetRecordsAsync(
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken = default) =>
            throw new InsightsDataSourceException("The sample source is unavailable.");
    }

    private sealed class ThrowingSuggestionStore : IInsightsSuggestionStore
    {
        public bool IsEnabled(string scopeKey, string suggestionId) =>
            throw new InsightsSuggestionStoreException("The suggestion store is unavailable.");

        public bool Toggle(string scopeKey, string suggestionId) =>
            throw new InsightsSuggestionStoreException("The suggestion store is unavailable.");
    }

    private sealed class FakeTodayTaskSource(IReadOnlyList<PlanTask> tasks) : ITodaySampleTaskSource
    {
        public Task<IReadOnlyList<PlanTask>> GetTasksAsync(DateOnly today, CancellationToken cancellationToken = default) =>
            Task.FromResult(tasks);
    }

    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
