using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class LoginModel : PageModel
{
    private readonly AuthService _auth;

    public LoginModel(AuthService auth)
    {
        _auth = auth;
    }

    [BindProperty]
    public LoginInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }
    public bool IsLocked { get; set; }

    public IActionResult OnGet(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Redirect("/intranet/");

        ViewData["ReturnUrl"] = returnUrl;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return Page();

        var (result, user) = await _auth.LoginAsync(Input.Email, Input.Password);

        switch (result)
        {
            case AuthService.LoginResult.Success:
                await _auth.SignInAsync(user!);
                return Redirect(returnUrl ?? "/intranet/");

            case AuthService.LoginResult.AccountLocked:
                IsLocked = true;
                ErrorMessage = "Din konto er midlertidigt låst. Prøv igen om 15 minutter.";
                break;

            case AuthService.LoginResult.AccountInactive:
                ErrorMessage = "Din konto er deaktiveret. Kontakt en administrator.";
                break;

            default:
                ErrorMessage = "Forkert e-mail eller adgangskode.";
                break;
        }

        return Page();
    }

    public class LoginInputModel
    {
        [Required(ErrorMessage = "E-mail er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adgangskode er påkrævet")]
        public string Password { get; set; } = string.Empty;
    }
}
