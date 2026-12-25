using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages;

public class IndexModel : PageModel
{
    private readonly GigService _gigService;
    private readonly IEmailService _emailService;
    private readonly AppDbContext _db;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(GigService gigService, IEmailService emailService, AppDbContext db, ILogger<IndexModel> logger)
    {
        _gigService = gigService;
        _emailService = emailService;
        _db = db;
        _logger = logger;
    }

    public List<Gig> FeaturedGigs { get; set; } = new();
    public List<Gig> RemainingGigs { get; set; } = new();
    public List<User> Musicians { get; set; } = new();

    [BindProperty]
    public BookingFormModel BookingForm { get; set; } = new();

    public bool BookingSuccess { get; set; }
    public bool BookingError { get; set; }

    public async Task OnGetAsync()
    {
        FeaturedGigs = await _gigService.GetPublicUpcomingGigsAsync(2);
        RemainingGigs = await _gigService.GetPublicRemainingGigsAsync(2);
        Musicians = await _db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .ToListAsync();
        ViewData["Musicians"] = Musicians;
    }

    public async Task<IActionResult> OnPostBookingAsync()
    {
        // Honeypot check
        if (!string.IsNullOrEmpty(BookingForm.Website))
        {
            _logger.LogWarning("Honeypot field filled — likely bot submission from {IP}",
                HttpContext.Connection.RemoteIpAddress);
            BookingSuccess = true; // fake success to bot
            FeaturedGigs = await _gigService.GetPublicUpcomingGigsAsync(2);
            RemainingGigs = await _gigService.GetPublicRemainingGigsAsync(2);
            return Page();
        }

        if (!ModelState.IsValid)
        {
            FeaturedGigs = await _gigService.GetPublicUpcomingGigsAsync(2);
            RemainingGigs = await _gigService.GetPublicRemainingGigsAsync(2);
            return Page();
        }

        try
        {
            await _emailService.SendBookingInquiryAsync(
                BookingForm.Name,
                BookingForm.Email,
                BookingForm.Phone,
                BookingForm.DateOrPeriod,
                BookingForm.EventType,
                BookingForm.Message);

            BookingSuccess = true;

            // AJAX request — return 200 with empty body
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return new OkResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send booking inquiry");
            BookingError = true;

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return StatusCode(500);
        }

        FeaturedGigs = await _gigService.GetPublicUpcomingGigsAsync(2);
        RemainingGigs = await _gigService.GetPublicRemainingGigsAsync(2);
        Musicians = await _db.Users.Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync();
        ViewData["Musicians"] = Musicians;
        return Page();
    }

    public class BookingFormModel
    {
        [Required(ErrorMessage = "Navn er påkrævet")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-mail er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Dato eller periode er påkrævet")]
        [MaxLength(200)]
        public string DateOrPeriod { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vælg arrangementstype")]
        public string EventType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Besked er påkrævet")]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        // Honeypot — must remain empty
        public string? Website { get; set; }
    }
}
