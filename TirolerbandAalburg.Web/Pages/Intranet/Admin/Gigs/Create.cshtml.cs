using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet.Admin.Gigs;

public class CreateModel : PageModel
{
    private readonly GigService _gigService;
    public CreateModel(GigService gigService) { _gigService = gigService; }

    [BindProperty]
    public GigFormModel Input { get; set; } = new();

    public void OnGet()
    {
        ViewData["ActivePage"] = "AdminGigs";
        Input.Status = GigStatus.Request;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ViewData["ActivePage"] = "AdminGigs";
        if (!ModelState.IsValid)
        {
            Input.AllMembers = await _gigService.GetAllActiveMembersAsync();
            return Page();
        }

        var createdById = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

        var gig = new Data.Models.Gig
        {
            Date           = Input.Date,
            StartTime      = Input.StartTime,
            EndTime        = Input.EndTime,
            LoadInTime     = Input.LoadInTime,
            SoundCheckTime = Input.SoundCheckTime,
            MeetingTime    = Input.MeetingTime,
            MeetingLocation = Input.MeetingLocation,
            VenueName      = Input.VenueName,
            VenueAddress   = Input.VenueAddress,
            EventType      = Input.EventType,
            ContactPerson  = Input.ContactPerson,
            ContactPhone   = Input.ContactPhone,
            ContactEmail   = Input.ContactEmail,
            PaymentDKK     = Input.PaymentDKK,
            PublicDescription = Input.PublicDescription,
            InternalNotes  = Input.InternalNotes,
            Status         = Input.Status,
            Transport      = Input.Transport,
            CleanerId      = Input.CleanerId,
            CreatedById    = createdById
        };

        var created = await _gigService.CreateGigAsync(gig, Input.DriverIds);
        TempData["Success"] = "Arrangement oprettet.";
        return Redirect($"/intranet/gig/{created.Id}");
    }

    public class GigFormModel
    {
        [Required(ErrorMessage = "Dato er påkrævet")]
        public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Required(ErrorMessage = "Starttidspunkt er påkrævet")]
        public TimeOnly StartTime { get; set; } = new TimeOnly(19, 0);

        public TimeOnly? EndTime { get; set; }
        public TimeOnly? LoadInTime { get; set; }
        public TimeOnly? SoundCheckTime { get; set; }
        public TimeOnly? MeetingTime { get; set; }
        [MaxLength(200)]
        public string? MeetingLocation { get; set; }

        [Required(ErrorMessage = "Spillestedsnavn er påkrævet")]
        [MaxLength(200)]
        public string VenueName { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? VenueAddress { get; set; }

        [Required(ErrorMessage = "Arrangementstype er påkrævet")]
        public EventType EventType { get; set; }

        [MaxLength(100)]
        public string? ContactPerson { get; set; }

        [MaxLength(50)]
        public string? ContactPhone { get; set; }

        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        [MaxLength(150)]
        public string? ContactEmail { get; set; }

        [Range(0, 9999999.99, ErrorMessage = "Ugyldig betalingsbeløb")]
        public decimal? PaymentDKK { get; set; }

        public string? PublicDescription { get; set; }
        public string? InternalNotes { get; set; }

        [Required]
        public GigStatus Status { get; set; } = GigStatus.Request;

        public string? Transport { get; set; }
        public int? CleanerId { get; set; }
        public List<int> DriverIds { get; set; } = new();
        public List<Data.Models.User> AllMembers { get; set; } = new();
    }
}
