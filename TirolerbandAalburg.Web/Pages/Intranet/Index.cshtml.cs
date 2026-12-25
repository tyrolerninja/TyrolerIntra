using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class IndexModel : PageModel
{
    private readonly GigService _gigService;
    public IndexModel(GigService gigService) { _gigService = gigService; }

    public List<Gig> PendingRsvpGigs { get; set; } = new();
    public List<Gig> NextGigs { get; set; } = new();
    public Gig? GigOfTheDay { get; set; }
    public List<User> AllMembers { get; set; } = new();
    public int CurrentUserId { get; set; }
    public bool IsAdmin { get; set; }

    public async Task OnGetAsync()
    {
        CurrentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        IsAdmin = User.IsInRole("Admin");
        var allGigs = await _gigService.GetIntranetAllFutureGigsAsync();
        AllMembers = await _gigService.GetAllActiveMembersAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        GigOfTheDay = allGigs.FirstOrDefault(g => g.Date == today);
        NextGigs = allGigs.Where(g => g.Date >= today).OrderBy(g => g.Date).ThenBy(g => g.StartTime).Take(2).ToList();
        PendingRsvpGigs = allGigs.Where(g => {
            var myRsvp = g.GigMembers.FirstOrDefault(gm => gm.UserId == CurrentUserId);
            return myRsvp == null || myRsvp.RsvpStatus == RsvpStatus.NoResponse;
        }).OrderBy(g => g.Date).ThenBy(g => g.StartTime).ToList();
        ViewData["ActivePage"] = "Dashboard";
    }

    public async Task<IActionResult> OnPostRsvpAsync(int gigId, RsvpStatus status)
    {
        CurrentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        var ok = await _gigService.UpdateMemberRsvpAsync(gigId, CurrentUserId, status);
        if (!ok)
            TempData["Error"] = "Fristen for tilmelding er overskredet.";
        else
            TempData["Success"] = "Dit svar er registreret.";
        return Redirect("/intranet/");
    }
}
