using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Web.Pages.Intranet.Admin.Gigs;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet.Admin.Gigs;

public class EditModel : PageModel
{
    private readonly GigService _gigService;
    public EditModel(GigService gigService) { _gigService = gigService; }

    [BindProperty]
    public CreateModel.GigFormModel Input { get; set; } = new();

    public int GigId { get; set; }
    public string OriginalStatus { get; set; } = "";
    public string OriginalMeetingTime { get; set; } = "";
    public string OriginalMeetingLocation { get; set; } = "";
    public string OriginalStartTime { get; set; } = "";
    public string OriginalEndTime { get; set; } = "";

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var gig = await _gigService.GetGigDetailAsync(id);
        if (gig == null) return NotFound();

        GigId = id;
        SetOriginalValues(gig);
        Input = new CreateModel.GigFormModel
        {
            Date              = gig.Date,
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
            Status            = gig.Status,
            Transport         = gig.Transport,
            CleanerId         = gig.CleanerId,
            DriverIds         = gig.GigDrivers.Select(gd => gd.UserId).ToList(),
            AllMembers        = await _gigService.GetAllActiveMembersAsync()
        };

        ViewData["ActivePage"] = "AdminGigs";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, bool sendNotification = false)
    {
        ViewData["ActivePage"] = "AdminGigs";
        if (!ModelState.IsValid)
        {
            GigId = id;
            Input.AllMembers = await _gigService.GetAllActiveMembersAsync();
            var existingGig = await _gigService.GetGigDetailAsync(id);
            if (existingGig == null) return NotFound();
            SetOriginalValues(existingGig);
            return Page();
        }

        var gig = await _gigService.GetGigDetailAsync(id);
        if (gig == null) return NotFound();

        gig.Date              = Input.Date;
        gig.StartTime         = Input.StartTime;
        gig.EndTime           = Input.EndTime;
        gig.LoadInTime        = Input.LoadInTime;
        gig.SoundCheckTime    = Input.SoundCheckTime;
        gig.MeetingTime       = Input.MeetingTime;
        gig.MeetingLocation   = Input.MeetingLocation;
        gig.VenueName         = Input.VenueName;
        gig.VenueAddress      = Input.VenueAddress;
        gig.EventType         = Input.EventType;
        gig.ContactPerson     = Input.ContactPerson;
        gig.ContactPhone      = Input.ContactPhone;
        gig.ContactEmail      = Input.ContactEmail;
        gig.PaymentDKK        = Input.PaymentDKK;
        gig.PublicDescription = Input.PublicDescription;
        gig.InternalNotes     = Input.InternalNotes;
        gig.Status            = Input.Status;
        gig.Transport         = Input.Transport;
        gig.CleanerId         = Input.CleanerId;

        await _gigService.UpdateGigAsync(gig, Input.DriverIds, sendNotification);
        TempData["Success"] = "Arrangement opdateret.";
        return Redirect($"/intranet/gig/{id}");
    }

    private void SetOriginalValues(TirolerbandAalburg.Data.Models.Gig gig)
    {
        OriginalStatus = gig.Status.ToString();
        OriginalMeetingTime = gig.MeetingTime?.ToString("HH:mm") ?? "";
        OriginalMeetingLocation = gig.MeetingLocation ?? "";
        OriginalStartTime = gig.StartTime.ToString("HH:mm");
        OriginalEndTime = gig.EndTime?.ToString("HH:mm") ?? "";
    }
}
