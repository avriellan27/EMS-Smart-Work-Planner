using System.Globalization;
using System.Text.Json;
using EMServices.Web.Models.Auth;
using EMServices.Web.Models.Insights;
using EMServices.Web.Services;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Insights;

public sealed class IndexModel(
    InsightsApiClient insightsApi,
    AccountApiClient accountApi,
    CurrentUserService currentUser) : PageModel
{
    public InsightsSummaryModel? Summary { get; private set; }
    public InsightsCategoriesModel? Categories { get; private set; }
    public InsightsWorkloadModel? Workload { get; private set; }
    public InsightsSuggestionsModel? Suggestions { get; private set; }
    public IReadOnlyList<Account> Officers { get; private set; } = [];
    public bool IsSupervisor => currentUser.Account?.Role == Roles.Supervisor;
    public bool IsEmpty => Summary?.TaskCount == 0;
    public string? ErrorMessage { get; private set; }
    public string? FeedbackMessage => TempData["InsightsFeedback"] as string;
    public string? FeedbackKind => TempData["InsightsFeedbackKind"] as string;
    public string FromDate { get; private set; } = "";
    public string ToDate { get; private set; } = "";
    public int? SelectedOfficerId { get; private set; }
    public string ScopeLabel => SelectedOfficerId is int id
        ? Officers.FirstOrDefault(officer => officer.Id == id)?.Name ?? "Selected officer"
        : "Team";

    public async Task<IActionResult> OnGetAsync(
        string? from,
        string? to,
        string? officerId,
        CancellationToken cancellationToken)
    {
        if (!TryGetSignedInAccount(out var account))
        {
            return Unauthorized();
        }

        var scope = ResolveOfficerScope(account, officerId);
        if (scope.Error is not null)
        {
            SetFilterValues(from, to, scope.OfficerId);
            ErrorMessage = scope.Error;
            return Page();
        }

        try
        {
            Officers = (await accountApi.AllAsync())
                .Where(officer => officer.Role == Roles.Officer)
                .OrderBy(officer => officer.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            SetFilterValues(from, to, scope.OfficerId);
            ErrorMessage = "The officer list could not be loaded. Check the API connection and retry.";
            return Page();
        }

        if (!TryResolveDateRange(from, to, out var dateFrom, out var dateTo, out var dateError))
        {
            SetFilterValues(from, to, scope.OfficerId);
            ErrorMessage = dateError;
            return Page();
        }

        SetFilterValues(dateFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            dateTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), scope.OfficerId);
        try
        {
            var summaryTask = insightsApi.GetSummaryAsync(dateFrom, dateTo, scope.OfficerId, cancellationToken);
            var categoriesTask = insightsApi.GetCategoriesAsync(dateFrom, dateTo, scope.OfficerId, cancellationToken);
            var workloadTask = insightsApi.GetWorkloadAsync(dateFrom, dateTo, scope.OfficerId, cancellationToken);
            var suggestionsTask = insightsApi.GetSuggestionsAsync(dateFrom, dateTo, scope.OfficerId, cancellationToken);
            await Task.WhenAll(summaryTask, categoriesTask, workloadTask, suggestionsTask);
            Summary = await summaryTask;
            Categories = await categoriesTask;
            Workload = await workloadTask;
            Suggestions = await suggestionsTask;
        }
        catch (InsightsApiException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            ErrorMessage = "Insights could not be loaded. Check the API connection and retry.";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostToggleAsync(
        string id,
        string? from,
        string? to,
        string? officerId,
        CancellationToken cancellationToken)
    {
        if (!TryGetSignedInAccount(out var account))
        {
            return Unauthorized();
        }

        var scope = ResolveOfficerScope(account, officerId);
        DateOnly dateFrom = default;
        DateOnly dateTo = default;
        var validDates = TryResolveDateRange(from, to, out dateFrom, out dateTo, out var dateError);
        if (scope.Error is not null || !validDates)
        {
            TempData["InsightsFeedback"] = scope.Error ?? dateError;
            TempData["InsightsFeedbackKind"] = "error";
            return RedirectToIndex(from, to, scope.OfficerId);
        }

        try
        {
            var result = await insightsApi.ToggleSuggestionAsync(id, dateFrom, dateTo, scope.OfficerId, cancellationToken);
            TempData["InsightsFeedback"] = result.IsEnabled ? "Suggestion enabled." : "Suggestion disabled.";
            TempData["InsightsFeedbackKind"] = "success";
        }
        catch (InsightsApiException exception)
        {
            TempData["InsightsFeedback"] = exception.Message;
            TempData["InsightsFeedbackKind"] = "error";
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            TempData["InsightsFeedback"] = "The suggestion could not be updated. Check the API connection and retry.";
            TempData["InsightsFeedbackKind"] = "error";
        }

        return RedirectToIndex(from, to, scope.OfficerId);
    }

    public async Task<IActionResult> OnGetExportAsync(
        string? from,
        string? to,
        string? officerId,
        CancellationToken cancellationToken)
    {
        if (!TryGetSignedInAccount(out var account))
        {
            return Unauthorized();
        }

        var scope = ResolveOfficerScope(account, officerId);
        DateOnly dateFrom = default;
        DateOnly dateTo = default;
        var validDates = TryResolveDateRange(from, to, out dateFrom, out dateTo, out var dateError);
        if (scope.Error is not null || !validDates)
        {
            TempData["InsightsFeedback"] = scope.Error ?? dateError;
            TempData["InsightsFeedbackKind"] = "error";
            return RedirectToIndex(from, to, scope.OfficerId);
        }

        try
        {
            var export = await insightsApi.ExportAsync(dateFrom, dateTo, scope.OfficerId, cancellationToken);
            return File(export.Content, export.ContentType, export.FileName);
        }
        catch (InsightsApiException exception)
        {
            TempData["InsightsFeedback"] = exception.Message;
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            TempData["InsightsFeedback"] = "The CSV export could not be generated. Check the API connection and retry.";
        }

        TempData["InsightsFeedbackKind"] = "error";
        return RedirectToIndex(from, to, scope.OfficerId);
    }

    private bool TryGetSignedInAccount(out Account account)
    {
        if (currentUser.Account is { } signedInAccount)
        {
            account = signedInAccount;
            return true;
        }

        account = null!;
        return false;
    }

    private OfficerScope ResolveOfficerScope(Account account, string? requestedOfficerId)
    {
        if (account.Role == Roles.Officer)
        {
            return new OfficerScope(account.Id, null);
        }

        if (account.Role != Roles.Supervisor)
        {
            return new OfficerScope(null, "Your account cannot access Insights.");
        }

        if (string.IsNullOrWhiteSpace(requestedOfficerId))
        {
            return new OfficerScope(null, null);
        }

        if (!int.TryParse(requestedOfficerId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
        {
            return new OfficerScope(null, "Choose a valid officer.");
        }

        return new OfficerScope(id, null);
    }

    private static bool TryResolveDateRange(
        string? from,
        string? to,
        out DateOnly dateFrom,
        out DateOnly dateTo,
        out string error)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(8));
        DateOnly parsedTo;
        if (string.IsNullOrWhiteSpace(to))
        {
            parsedTo = today;
        }
        else if (!DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTo))
        {
            dateFrom = default;
            dateTo = default;
            error = "Enter dates in yyyy-mm-dd format.";
            return false;
        }

        DateOnly parsedFrom;
        if (string.IsNullOrWhiteSpace(from))
        {
            parsedFrom = parsedTo.AddDays(-29);
        }
        else if (!DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedFrom))
        {
            dateFrom = default;
            dateTo = default;
            error = "Enter dates in yyyy-mm-dd format.";
            return false;
        }

        if (parsedFrom > parsedTo)
        {
            dateFrom = parsedFrom;
            dateTo = parsedTo;
            error = "The start date must be on or before the end date.";
            return false;
        }

        dateFrom = parsedFrom;
        dateTo = parsedTo;
        error = "";
        return true;
    }

    private void SetFilterValues(string? from, string? to, int? officerId)
    {
        FromDate = from ?? "";
        ToDate = to ?? "";
        SelectedOfficerId = IsSupervisor ? officerId : null;
    }

    private RedirectToPageResult RedirectToIndex(string? from, string? to, int? officerId) =>
        RedirectToPage("/Insights/Index", new
        {
            from,
            to,
            officerId = IsSupervisor ? officerId?.ToString(CultureInfo.InvariantCulture) : null
        });

    private static bool IsRequestFailure(Exception exception) =>
        exception is HttpRequestException or JsonException or TaskCanceledException;

    private sealed record OfficerScope(int? OfficerId, string? Error);
}
