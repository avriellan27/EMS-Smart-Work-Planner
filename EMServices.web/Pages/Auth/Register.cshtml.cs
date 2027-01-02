using System.ComponentModel.DataAnnotations;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Create account. The API always makes an Estate Officer; only an admin can change someone's role.
public sealed class RegisterModel(AccountApiClient api) : PageModel
{
    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [MinLength(2, ErrorMessage = "Enter your full name.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Use at least 5 characters.")]
        [MinLength(5, ErrorMessage = "Use at least 5 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    [BindProperty] public InputModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var (account, error) = await api.CreateAsync(Input.Name, Input.Password);
        if (error is not null)
        {
            ModelState.AddModelError(error.Contains("characters") ? "Input.Password" : "Input.Name", error);
            return Page();
        }

        await api.LogAsync(account!.Name, "Account created");
        return RedirectToPage("/Auth/Index", new { reason = "created" });
    }
}
