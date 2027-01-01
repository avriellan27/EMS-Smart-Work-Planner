using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EMServices.Web.Models.Today;

namespace EMServices.Web.Services.Today;

public sealed class TodayApiClient(HttpClient httpClient)
{
    private const string MoveFailedMessage = "Could not move the task.";

    public async Task<TodayPlanResponse?> GetTodayPlanAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await httpClient.GetFromJsonAsync<TodayPlanResponse>("api/plan/today", cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<MoveTaskResult> MoveTaskAsync(
        int taskId,
        string direction,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/plan/move",
                new { taskId, direction },
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return new MoveTaskResult(MoveOutcome.Moved, "Task moved.");
            }

            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound)
            {
                var problem = await response.Content.ReadFromJsonAsync<MoveProblemDto>(cancellationToken);
                if (problem?.Detail is { } detail && !string.IsNullOrWhiteSpace(detail))
                {
                    return new MoveTaskResult(MoveOutcome.Rejected, detail);
                }
            }

            return new MoveTaskResult(MoveOutcome.Failed, MoveFailedMessage);
        }
        catch (Exception)
        {
            return new MoveTaskResult(MoveOutcome.Failed, MoveFailedMessage);
        }
    }
}

internal sealed class MoveProblemDto
{
    [JsonPropertyName("detail")]
    public string? Detail { get; init; }
}