using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EMServices.Web.Models.OpsCentre;

namespace EMServices.Web.Services;

public sealed class OpsCentreApiException(HttpStatusCode statusCode, string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;
}

public sealed class OpsCentreApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OpsAlertListResponse> GetAlertsAsync(int skip = 0, int take = 5, CancellationToken cancellationToken = default) =>
        await SendAsync<OpsAlertListResponse>(new HttpRequestMessage(HttpMethod.Get, $"api/ops-alerts?skip={skip}&take={take}"), cancellationToken);

    public async Task<IReadOnlyList<OfficerBoardItemDto>> GetOfficerBoardAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<IReadOnlyList<OfficerBoardItemDto>>(new HttpRequestMessage(HttpMethod.Get, "api/ops-alerts/board"), cancellationToken);

    public async Task<ConvertAlertResponse> ConvertAsync(int id, ConvertAlertRequest request, CancellationToken cancellationToken = default) =>
        await SendAsync<ConvertAlertResponse>(new HttpRequestMessage(HttpMethod.Post, $"api/ops-alerts/{id}/convert")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        }, cancellationToken);

    public async Task<OpsAlertDto> DismissAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync<OpsAlertDto>(new HttpRequestMessage(HttpMethod.Post, $"api/ops-alerts/{id}/dismiss"), cancellationToken);

    public async Task<OpsAlertDto> UndoDismissAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync<OpsAlertDto>(new HttpRequestMessage(HttpMethod.Post, $"api/ops-alerts/{id}/undo-dismiss"), cancellationToken);

    public async Task<OpsAlertDto> CreateDemoAlertAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<OpsAlertDto>(new HttpRequestMessage(HttpMethod.Post, "api/ops-alerts/demo"), cancellationToken);

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await httpClient.SendAsync(request, cancellationToken))
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadFromJsonAsync<OpsAlertErrorResponse>(JsonOptions, cancellationToken);
                throw new OpsCentreApiException(response.StatusCode, error?.Message ?? "The Ops Centre service returned an error.", error?.Errors);
            }

            var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            return result ?? throw new JsonException("The Ops Centre service returned an empty response.");
        }
    }
}
