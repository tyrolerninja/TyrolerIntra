using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class LogoutModel : PageModel
{
    private readonly AuthService _auth;
    public LogoutModel(AuthService auth) { _auth = auth; }

    public async Task<IActionResult> OnPostAsync()
    {
        await _auth.SignOutAsync();
        return Redirect("/intranet/login");
    }

    public IActionResult OnGet() => Redirect("/intranet/");
}
