using System.Net;
using System.Net.Http.Json;
using EMServices.Web.Models.ActivityLog;
using EMServices.Web.Models.Auth;

namespace EMServices.Web.Services.Auth;

// Talks to the accounts and activity log endpoints in EMServices.api (the shared database).
// Methods that change something return an error message, or null if it worked.
public sealed class AccountApiClient(HttpClient http)
{
    private sealed record ErrorBody(string Error);

    public async Task<LoginResult> LoginAsync(string name, string password) =>
        await ReadAsync<LoginResult>(await http.PostAsJsonAsync("api/accounts/login", new { name, password }))
        ?? new LoginResult { Outcome = "NoAccount" };

    public async Task<Account?> GetAsync(int id) => await GetOrNullAsync<Account>($"api/accounts/{id}");

    public async Task<Account?> FindAsync(string name) =>
        string.IsNullOrWhiteSpace(name) ? null : await GetOrNullAsync<Account>($"api/accounts/by-name/{Uri.EscapeDataString(name.Trim())}");

    public async Task<List<Account>> AllAsync() => await http.GetFromJsonAsync<List<Account>>("api/accounts") ?? [];

    public async Task<(Account? Account, string? Error)> CreateAsync(string name, string password)
    {
        var res = await http.PostAsJsonAsync("api/accounts", new { name, password });
        return res.IsSuccessStatusCode ? (await ReadAsync<Account>(res), null) : (null, await ErrorAsync(res));
    }

    public async Task<bool> CheckPasswordAsync(int id, string password) =>
        await ReadAsync<bool>(await http.PostAsJsonAsync($"api/accounts/{id}/check-password", new { password }));

    public async Task<string?> SetPasswordAsync(int id, string password) =>
        await ErrorAsync(await http.PutAsJsonAsync($"api/accounts/{id}/password", new { password }));

    public async Task<string?> UnlockAsync(int id) =>
        await ErrorAsync(await http.PostAsync($"api/accounts/{id}/unlock", null));

    public async Task<(string? TempPassword, string? Error)> ResetPasswordAsync(int id)
    {
        var res = await http.PostAsync($"api/accounts/{id}/reset-password", null);
        if (!res.IsSuccessStatusCode) return (null, await ErrorAsync(res));
        var body = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        return (body?.GetValueOrDefault("tempPassword"), null);
    }

    public async Task<string?> UpdateAsync(int id, string name, string role) =>
        await ErrorAsync(await http.PutAsJsonAsync($"api/accounts/{id}", new { name, role }));

    public async Task<string?> PairBuddiesAsync(int id, int buddyId) =>
        await ErrorAsync(await http.PostAsJsonAsync($"api/accounts/{id}/buddy", new { buddyId }));

    public async Task<string?> DeleteAsync(int id) =>
        await ErrorAsync(await http.DeleteAsync($"api/accounts/{id}"));

    public async Task ResetDemoAsync() => (await http.PostAsync("api/accounts/reset-demo", null)).EnsureSuccessStatusCode();

    public async Task LogAsync(string userName, string action) =>
        (await http.PostAsJsonAsync("api/activity", new { userName, action })).EnsureSuccessStatusCode();

    public async Task<List<ActivityEntry>> ActivityAsync(string? search) =>
        await http.GetFromJsonAsync<List<ActivityEntry>>($"api/activity?q={Uri.EscapeDataString(search ?? "")}") ?? [];

    // ---------- helpers ----------
    private async Task<T?> GetOrNullAsync<T>(string url)
    {
        var res = await http.GetAsync(url);
        if (res.StatusCode == HttpStatusCode.NotFound) return default;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>();
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage res)
    {
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>();
    }

    private static async Task<string?> ErrorAsync(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return null;
        try { return (await res.Content.ReadFromJsonAsync<ErrorBody>())?.Error ?? "Something went wrong."; }
        catch { return "Something went wrong."; }
    }
}
