using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Admin;

// Accounts list (admin only, see Program.cs).
public sealed class IndexModel(AccountApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<Account> Accounts { get; set; } = [];

    public async Task OnGetAsync() =>
        Accounts = (await api.AllAsync())
            .Where(a => string.IsNullOrWhiteSpace(Q) || a.Name.Contains(Q, StringComparison.OrdinalIgnoreCase))
            .ToList();
}
