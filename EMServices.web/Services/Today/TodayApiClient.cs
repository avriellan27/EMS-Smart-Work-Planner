using System.Net.Http.Json;
using EMServices.Web.Models.Today;

namespace EMServices.Web.Services.Today;

public sealed class TodayApiClient(HttpClient httpClient)
{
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
}
