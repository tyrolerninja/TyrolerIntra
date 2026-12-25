using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Models;

namespace TirolerbandAalburg.Web.Pages.Intranet.Admin;

public class AssistenterModel : PageModel
{
    private readonly AppDbContext _db;
    public AssistenterModel(AppDbContext db) { _db = db; }

    public List<Assistant> Assistants { get; set; } = new();
    public AssistantFormModel CreateInput { get; set; } = new();
    public AssistantFormModel EditInput { get; set; } = new();

    public async Task OnGetAsync()
    {
        Assistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
        ViewData["ActivePage"] = "AdminAssistenter";
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var valid = await TryUpdateModelAsync(CreateInput, nameof(CreateInput));
        if (string.IsNullOrWhiteSpace(CreateInput.Name))
            ModelState.AddModelError("CreateInput.Name", "Navn er påkrævet");
        if (!valid || !ModelState.IsValid)
        {
            Assistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
            ViewData["OpenModal"] = "createModal";
            return Page();
        }

        var name = CreateInput.Name.Trim();
        _db.Assistants.Add(new Assistant
        {
            Name = name,
            Instrument = NormalizeOptional(CreateInput.Instrument),
            Phone = NormalizeOptional(CreateInput.Phone),
            Email = NormalizeOptional(CreateInput.Email),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Assistent '{name}' oprettet.";
        return Redirect("/intranet/admin/assistenter");
    }

    public async Task<IActionResult> OnPostEditAsync()
    {
        var valid = await TryUpdateModelAsync(EditInput, nameof(EditInput));
        if (string.IsNullOrWhiteSpace(EditInput.Name))
            ModelState.AddModelError("EditInput.Name", "Navn er påkrævet");
        if (!valid || !ModelState.IsValid)
        {
            Assistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
            ViewData["OpenModal"] = "editModal";
            return Page();
        }

        if (EditInput.Id <= 0)
        {
            ModelState.AddModelError("EditInput.Id", "Ugyldigt assistent-id");
            Assistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
            ViewData["OpenModal"] = "editModal";
            return Page();
        }

        var asst = await _db.Assistants.FindAsync(EditInput.Id);
        if (asst == null) return NotFound();

        asst.Name = EditInput.Name.Trim();
        asst.Instrument = NormalizeOptional(EditInput.Instrument);
        asst.Phone = NormalizeOptional(EditInput.Phone);
        asst.Email = NormalizeOptional(EditInput.Email);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Assistent '{asst.Name}' opdateret.";
        return Redirect("/intranet/admin/assistenter");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var asst = await _db.Assistants
            .Include(a => a.GigAssistants)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asst == null) return NotFound();

        // Only allow deletion if not assigned to any future gig
        var today = DateOnly.FromDateTime(DateTime.Today);
        var hasFutureGig = asst.GigAssistants
            .Join(_db.Gigs, ga => ga.GigId, g => g.Id, (ga, g) => g)
            .Any(g => g.Date >= today);

        if (hasFutureGig)
        {
            TempData["Error"] = $"'{asst.Name}' er tilknyttet et eller flere kommende arrangementer og kan ikke slettes.";
            return Redirect("/intranet/admin/assistenter");
        }

        _db.Assistants.Remove(asst);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Assistent '{asst.Name}' slettet.";
        return Redirect("/intranet/admin/assistenter");
    }

    public class AssistantFormModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Navn er påkrævet")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Instrument { get; set; }

        [MaxLength(50)]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        [MaxLength(150)]
        public string? Email { get; set; }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
