using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet.Admin.Gigs;

public class CopyModel : PageModel
{
    private readonly GigService _gigService;
    public CopyModel(GigService gigService) { _gigService = gigService; }

    [BindProperty]
    public CreateModel.GigFormModel Input { get; set; } = new();

    [BindProperty]
    public int SourceGigId { get; set; }

    public string SourceVenueName { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var gig = await _gigService.GetGigDetailAsync(id);
        if (gig == null) return NotFound();

        SourceGigId = id;
        SourceVenueName = gig.VenueName;

        Input = new CreateModel.GigFormModel
        {
            Date              = AddYear(gig.Date),
            StartTime         = gig.StartTime,
            EndTime           = gig.EndTime,
            LoadInTime        = gig.LoadInTime,
            SoundCheckTime    = gig.SoundCheckTime,
            MeetingTime       = gig.MeetingTime,
            MeetingLocation   = gig.MeetingLocation,
            VenueName         = gig.VenueName,
            VenueAddress      = gig.VenueAddress,
            EventType         = gig.EventType,
            ContactPerson     = gig.ContactPerson,
            ContactPhone      = gig.ContactPhone,
            ContactEmail      = gig.ContactEmail,
            PaymentDKK        = gig.PaymentDKK,
            PublicDescription = gig.PublicDescription,
            InternalNotes     = gig.InternalNotes,
            Status            = GigStatus.Request,
            Transport         = gig.Transport,
            CleanerId         = gig.CleanerId,
            DriverIds         = gig.GigDrivers.Select(gd => gd.UserId).ToList(),
            AllMembers        = await _gigService.GetAllActiveMembersAsync()
        };

        ViewData["ActivePage"] = "AdminGigs";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ViewData["ActivePage"] = "AdminGigs";
        if (!ModelState.IsValid)
        {
            Input.AllMembers = await _gigService.GetAllActiveMembersAsync();
            return Page();
        }

        var sourceGig = await _gigService.GetGigDetailAsync(SourceGigId);
        if (sourceGig == null) return NotFound();

        var createdById = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

        var gig = new Data.Models.Gig
        {
            Date              = Input.Date,
            StartTime         = Input.StartTime,
            EndTime           = Input.EndTime,
            LoadInTime        = Input.LoadInTime,
            SoundCheckTime    = Input.SoundCheckTime,
            MeetingTime       = Input.MeetingTime,
            MeetingLocation   = Input.MeetingLocation,
            VenueName         = Input.VenueName,
            VenueAddress      = Input.VenueAddress,
            EventType         = Input.EventType,
            ContactPerson     = Input.ContactPerson,
            ContactPhone      = Input.ContactPhone,
            ContactEmail      = Input.ContactEmail,
            PaymentDKK        = Input.PaymentDKK,
            PublicDescription = Input.PublicDescription,
            InternalNotes     = Input.InternalNotes,
            Status            = Input.Status,
            Transport         = Input.Transport,
            CleanerId         = Input.CleanerId,
            CreatedById       = createdById
        };

        var assistantIds = sourceGig.GigAssistants.Select(ga => ga.AssistantId).ToList();
        var created = await _gigService.CreateGigAsync(gig, Input.DriverIds, assistantIds);

        TempData["Success"] = $"Arrangement kopieret fra {SourceVenueName}.";
        return Redirect($"/intranet/gig/{created.Id}");
    }

    private static DateOnly AddYear(DateOnly date) => date.AddYears(1);
}
