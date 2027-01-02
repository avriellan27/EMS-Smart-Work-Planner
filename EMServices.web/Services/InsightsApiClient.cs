using System.Net.Http.Json;
using System.Text.Json;
using EMServices.Web.Models.Insights;

namespace EMServices.Web.Services;

public sealed class InsightsApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<InsightsSummaryModel> GetSummaryAsync(DateOnly from, DateOnly to, int? officerId, CancellationToken cancellationToken = default) =>
        GetAsync<InsightsSummaryModel>($"api/insights/summary{BuildQuery(from, to, officerId)}", cancellationToken);

    public Task<InsightsCategoriesModel> GetCategoriesAsync(DateOnly from, DateOnly to, int? officerId, CancellationToken cancellationToken = default) =>
        GetAsync<InsightsCategoriesModel>($"api/insights/categories{BuildQuery(from, to, officerId)}", cancellationToken);

    public Task<InsightsWorkloadModel> GetWorkloadAsync(DateOnly from, DateOnly to, int? officerId, CancellationToken cancellationToken = default) =>
        GetAsync<InsightsWorkloadModel>($"api/insights/workload{BuildQuery(from, to, officerId)}", cancellationToken);

    public Task<InsightsSuggestionsModel> GetSuggestionsAsync(DateOnly from, DateOnly to, int? officerId, CancellationToken cancellationToken = default) =>
        GetAsync<InsightsSuggestionsModel>($"api/insights/suggestions{BuildQuery(from, to, officerId)}", cancellationToken);

    public Task<InsightsSuggestionToggleModel> ToggleSuggestionAsync(
        string id,
        DateOnly from,
        DateOnly to,
        int? officerId,
        CancellationToken cancellationToken = default) =>
        SendAsync<InsightsSuggestionToggleModel>(
            new HttpRequestMessage(HttpMethod.Post, $"api/insights/suggestions/{Uri.EscapeDataString(id)}/toggle{BuildQuery(from, to, officerId)}"),
            cancellationToken);

    public async Task<InsightsExportFile> ExportAsync(
        DateOnly from,
        DateOnly to,
        int? officerId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"api/insights/export{BuildQuery(from, to, officerId)}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return new InsightsExportFile(
            await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType?.ToString() ?? "text/csv; charset=utf-8",
            response.Content.Headers.ContentDisposition?.FileNameStar ??
                response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ??
                "insights.csv");
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(path, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await httpClient.SendAsync(request, cancellationToken))
        {
            return await ReadAsync<T>(response, cancellationToken);
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken)
            ?? throw new JsonException("The Insights API returned an empty response.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        InsightsApiProblem? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<InsightsApiProblem>(JsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
        }

        var message = problem?.Detail ?? problem?.Title ?? "The Insights service returned an error.";
        throw new InsightsApiException(response.StatusCode, message);
    }

    private static string BuildQuery(DateOnly from, DateOnly to, int? officerId)
    {
        var query = $"?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        return officerId is int id ? $"{query}&officerId={id}" : query;
    }
}
