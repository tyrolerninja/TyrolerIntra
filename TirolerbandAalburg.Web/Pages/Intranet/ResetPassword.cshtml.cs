using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class ResetPasswordModel : PageModel
{
    private readonly AuthService _auth;
    public ResetPasswordModel(AuthService auth) { _auth = auth; }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public ResetInputModel Input { get; set; } = new();

    public bool TokenInvalid { get; set; }
    public bool Success { get; set; }

    public void OnGet()
    {
        if (string.IsNullOrWhiteSpace(Token))
            TokenInvalid = true;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            TokenInvalid = true;
            return Page();
        }

        if (!ModelState.IsValid)
            return Page();

        var ok = await _auth.ResetPasswordAsync(Token, Input.NewPassword);
        if (!ok)
        {
            TokenInvalid = true;
            return Page();
        }

        TempData["Success"] = "Din adgangskode er opdateret. Du kan nu logge ind.";
        return Redirect("/intranet/login");
    }

    public class ResetInputModel
    {
        [Required(ErrorMessage = "Adgangskode er påkrævet")]
        [MinLength(8, ErrorMessage = "Adgangskoden skal være mindst 8 tegn")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bekræft adgangskode")]
        [Compare(nameof(NewPassword), ErrorMessage = "Adgangskoderne stemmer ikke overens")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
