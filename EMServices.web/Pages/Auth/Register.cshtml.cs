using System.ComponentModel.DataAnnotations;
using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EMServices.Web.Pages.Auth;

// Create account. Always an Estate Officer; only an admin can change someone's role.
public sealed class RegisterModel(AccountStore store) : PageModel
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

    public IActionResult OnPost()
    {
        if (ModelState.IsValid && store.Find(Input.Name) is not null)
            ModelState.AddModelError("Input.Name", "An account with this name already exists.");
        if (!ModelState.IsValid) return Page();

        var account = store.Create(Input.Name, Input.Password, Roles.Officer);
        store.Log(account.Name, "Account created");
        return RedirectToPage("/Auth/Index", new { reason = "created" });
    }
}
