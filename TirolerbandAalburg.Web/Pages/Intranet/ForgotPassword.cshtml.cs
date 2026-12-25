using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class ForgotPasswordModel : PageModel
{
    private readonly AuthService _auth;
    private readonly IConfiguration _config;

    public ForgotPasswordModel(AuthService auth, IConfiguration config)
    {
        _auth = auth;
        _config = config;
    }

    [BindProperty]
    public ForgotInputModel Input { get; set; } = new();

    public bool EmailSent { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var baseUrl = _config["AppBaseUrl"] ?? "https://www.tirolerbandaalburg.dk";
        await _auth.InitiatePasswordResetAsync(Input.Email, baseUrl);

        // Always show success — don't reveal if email exists
        EmailSent = true;
        return Page();
    }

    public class ForgotInputModel
    {
        [Required(ErrorMessage = "E-mail er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        public string Email { get; set; } = string.Empty;
    }
}
