using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Officers;

// Manage Officers (supervisor only, see Program.cs).
public sealed class IndexModel(AccountApiClient api) : PageModel
{
    public List<Account> Officers { get; set; } = [];
    public List<Account> Supervisors { get; set; } = [];

    public async Task OnGetAsync()
    {
        var all = await api.AllAsync();
        Officers = all.Where(a => a.Role == Roles.Officer).ToList();
        Supervisors = all.Where(a => a.Role == Roles.Supervisor).ToList();
    }
}
