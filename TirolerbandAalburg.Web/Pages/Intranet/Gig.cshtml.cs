using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet;

public class GigModel : PageModel
{
    private readonly GigService _gigService;
    private readonly AppDbContext _db;

    public GigModel(GigService gigService, AppDbContext db)
    {
        _gigService = gigService;
        _db = db;
    }

    public Data.Models.Gig Gig { get; set; } = null!;
    public List<User> AllActiveMembers { get; set; } = new();
    public GigRsvpSummary RsvpSummary { get; set; } = new(0, 0, 0);
    public List<Assistant> AllAssistants { get; set; } = new();
    public int CurrentUserId { get; set; }
    public bool IsAdmin { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var gig = await _gigService.GetGigDetailAsync(id);
        if (gig == null) return NotFound();

        Gig = gig;
        CurrentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        IsAdmin = User.IsInRole("Admin");
        AllActiveMembers = await _gigService.GetAllActiveMembersAsync();
        RsvpSummary = GigRsvpSummary.For(gig, AllActiveMembers);

        if (IsAdmin)
        {
            AllAssistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
        }

        ViewData["ActivePage"] = "Kalender";
        return Page();
    }

    // Member self-RSVP
    public async Task<IActionResult> OnPostRsvpAsync(int id, RsvpStatus status)
    {
        CurrentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        var ok = await _gigService.UpdateMemberRsvpAsync(id, CurrentUserId, status);
        TempData[ok ? "Success" : "Error"] = ok
            ? "Dit svar er registreret."
            : "Fristen er overskredet.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: update gig status
    public async Task<IActionResult> OnPostStatusAsync(int id, GigStatus status, bool sendNotification = false)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.UpdateGigStatusAsync(id, status, sendNotification);
        TempData["Success"] = "Status opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: update RSVP deadline
    public async Task<IActionResult> OnPostDeadlineAsync(int id, DateOnly? rsvpDeadline)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.UpdateGigRsvpDeadlineAsync(id, rsvpDeadline);
        TempData["Success"] = "RSVP-frist opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: override a member's RSVP
    public async Task<IActionResult> OnPostAdminRsvpAsync(int id, int userId, RsvpStatus status)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.AdminSetRsvpAsync(id, userId, status);
        TempData["Success"] = "RSVP opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: update assistant assignments
    public async Task<IActionResult> OnPostAssistantsAsync(int id, List<int>? assistantIds)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.UpdateGigAssistantsAsync(id, assistantIds ?? new List<int>());
        TempData["Success"] = "Assistentliste opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: send RSVP reminders
    public async Task<IActionResult> OnPostRemindersAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        var count = await _gigService.SendRsvpRemindersAsync(id);
        TempData["Success"] = count > 0
            ? $"Påmindelser sendt til {count} medlem(mer) uden svar."
            : "Alle inviterede har allerede svaret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: delete gig
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        var ok = await _gigService.DeleteGigAsync(id);
        if (!ok)
        {
            TempData["Error"] = "Arrangementet kunne ikke slettes.";
            return Redirect($"/intranet/gig/{id}");
        }
        TempData["Success"] = "Arrangement slettet.";
        return Redirect("/intranet/kalender");
    }

    // Admin: update drivers
    public async Task<IActionResult> OnPostDriversAsync(int id, List<int>? driverIds)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.UpdateGigDriversAsync(id, driverIds ?? new List<int>());
        TempData["Success"] = "Kørerliste opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: update transport and cleaner
    public async Task<IActionResult> OnPostTransportAsync(int id, string? transport, int? cleanerId)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        await _gigService.UpdateGigTransportAsync(id, transport, cleanerId);
        TempData["Success"] = "Transport og rengøring opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    // Admin: auto-accept after deadline
    public async Task<IActionResult> OnPostAutoAcceptAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        var count = await _gigService.AutoAcceptAfterDeadlineAsync(id);
        TempData["Success"] = count > 0
            ? $"{count} medlem(mer) automatisk accepteret efter frist."
            : "Ingen medlemmer at acceptere.";
        return Redirect($"/intranet/gig/{id}");
    }
}
