using System.Globalization;
using System.Text;
using EMServices.Api.Dtos.Insights;
using EMServices.Api.Services.Insights;
using Microsoft.AspNetCore.Mvc;

namespace EMServices.Api.Controllers;

[ApiController]
[Route("api/insights")]
public sealed class InsightsController(InsightsService insightsService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<InsightsSummaryDto>> GetSummary(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.GetSummaryAsync(from, to, officerId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("categories")]
    public async Task<ActionResult<InsightsCategoriesDto>> GetCategories(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.GetCategoriesAsync(from, to, officerId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("workload")]
    public async Task<ActionResult<InsightsWorkloadDto>> GetWorkload(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.GetWorkloadAsync(from, to, officerId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("suggestions")]
    public async Task<ActionResult<InsightsSuggestionsDto>> GetSuggestions(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.GetSuggestionsAsync(from, to, officerId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("suggestions/{id}/toggle")]
    public async Task<ActionResult<InsightsSuggestionToggleDto>> ToggleSuggestion(
        string id,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.ToggleSuggestionAsync(id, from, to, officerId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? officerId,
        CancellationToken cancellationToken)
    {
        var result = await insightsService.GetExportRowsAsync(from, to, officerId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(
                statusCode: result.StatusCode,
                title: result.StatusCode == 400 ? "Invalid Insights request" : "Insights request failed",
                detail: result.ErrorDetail);
        }

        return File(Encoding.UTF8.GetBytes(ToCsv(result.Value!)), "text/csv; charset=utf-8", "insights.csv");
    }

    private ActionResult<T> ToActionResult<T>(InsightsResult<T> result) => result.Succeeded
        ? Ok(result.Value)
        : Problem(
            statusCode: result.StatusCode,
            title: result.StatusCode == 400 ? "Invalid Insights request" : "Insights request failed",
            detail: result.ErrorDetail);

    private static string ToCsv(IReadOnlyList<InsightsExportRow> rows)
    {
        var csv = new StringBuilder("date,officerId,officerName,category,taskCount,units,completedTaskCount,completedUnits,completionRate\r\n");
        foreach (var row in rows)
        {
            csv.Append(CsvField(row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).Append(',')
                .Append(row.OfficerId.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(CsvField(row.OfficerName)).Append(',')
                .Append(CsvField(row.Category)).Append(',')
                .Append(row.TaskCount.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(row.Units.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(row.CompletedTaskCount.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(row.CompletedUnits.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(row.CompletionRate.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }

        return csv.ToString();
    }

    private static string CsvField(string value)
    {
        var firstVisibleCharacter = value.TrimStart().FirstOrDefault();
        if (firstVisibleCharacter is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = $"'{value}";
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
