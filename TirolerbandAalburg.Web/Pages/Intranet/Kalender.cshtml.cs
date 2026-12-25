using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class KalenderModel : PageModel
{
    private readonly GigService _gigService;
    public KalenderModel(GigService gigService) { _gigService = gigService; }

    public List<Gig> FutureGigs { get; set; } = new();
    public List<Gig> PastGigs { get; set; } = new();

    public async Task OnGetAsync()
    {
        var allGigs = await _gigService.GetIntranetCalendarGigsAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        FutureGigs = allGigs.Where(g => g.Date >= today).ToList();
        PastGigs = allGigs.Where(g => g.Date < today).OrderByDescending(g => g.Date).ToList();
        ViewData["ActivePage"] = "Kalender";
    }
}
