using System.Net;
using System.Net.Http.Json;
using EMServices.Web.Models.Buddy;

namespace EMServices.Web.Services.Buddy;

public sealed class BuddyApiClient(HttpClient httpClient)
{
    private const string Unreachable = "Could not reach the server. Please try again.";

    public async Task<BuddyBoard?> GetBoardAsync(string officer, CancellationToken cancellationToken = default)
    {
        try
        {
            return await httpClient.GetFromJsonAsync<BuddyBoard>($"api/buddy?officer={Uri.EscapeDataString(officer)}", cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Returns an error message, or null if it worked.
    public async Task<string?> PostAsync(string action, object body)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync($"api/buddy/{action}", body);
            if (response.IsSuccessStatusCode) return null;
            if (response.StatusCode != HttpStatusCode.BadRequest) return Unreachable;

            var problem = await response.Content.ReadFromJsonAsync<ApiError>();
            return problem?.Error ?? "Please check what you entered.";
        }
        catch (Exception)
        {
            return Unreachable;
        }
    }

    private sealed record ApiError(string? Error);
}
