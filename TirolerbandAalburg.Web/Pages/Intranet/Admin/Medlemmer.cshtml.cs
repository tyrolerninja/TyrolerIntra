using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Services;

namespace TirolerbandAalburg.Web.Pages.Intranet.Admin;

public class MedlemmerModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;

    public MedlemmerModel(AppDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    public List<User> Users { get; set; } = new();

    public CreateUserModel CreateInput { get; set; } = new();

    public EditUserModel EditInput { get; set; } = new();

    public async Task OnGetAsync()
    {
        Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
        ViewData["ActivePage"] = "AdminMedlemmer";
    }

    // Create new user
    public async Task<IActionResult> OnPostCreateAsync()
    {
        var valid = await TryUpdateModelAsync(CreateInput, nameof(CreateInput));
        if (string.IsNullOrWhiteSpace(CreateInput.Name))
            ModelState.AddModelError("CreateInput.Name", "Navn er påkrævet");
        if (!valid || !ModelState.IsValid)
        {
            Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
            ViewData["OpenModal"] = "createModal";
            return Page();
        }

        if (await _db.Users.AnyAsync(u => u.Email == CreateInput.Email.ToLowerInvariant()))
        {
            ModelState.AddModelError("CreateInput.Email", "Denne e-mail er allerede i brug.");
            Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
            ViewData["OpenModal"] = "createModal";
            return Page();
        }

        var now = DateTime.UtcNow;
        _db.Users.Add(new User
        {
            Name         = CreateInput.Name,
            Email        = CreateInput.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(CreateInput.Password, workFactor: 12),
            Role         = CreateInput.Role,
            Instrument   = CreateInput.Instrument,
            IsActive     = true,
            CreatedAt    = now,
            UpdatedAt    = now
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Medlem '{CreateInput.Name}' oprettet.";
        return Redirect("/intranet/admin/medlemmer");
    }

    // Edit user (name, email, instrument, role)
    public async Task<IActionResult> OnPostEditAsync()
    {
        var valid = await TryUpdateModelAsync(EditInput, nameof(EditInput));
        if (string.IsNullOrWhiteSpace(EditInput.Name))
            ModelState.AddModelError("EditInput.Name", "Navn er påkrævet");
        if (!valid || !ModelState.IsValid)
        {
            Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
            ViewData["OpenModal"] = "editModal";
            return Page();
        }

        var user = await _db.Users.FindAsync(EditInput.Id);
        if (user == null) return NotFound();

        // Check email uniqueness (excluding self)
        if (await _db.Users.AnyAsync(u => u.Email == EditInput.Email.ToLowerInvariant() && u.Id != EditInput.Id))
        {
            ModelState.AddModelError("EditInput.Email", "Denne e-mail er allerede i brug af et andet medlem.");
            Users = await _db.Users.OrderBy(u => u.Name).ToListAsync();
            ViewData["OpenModal"] = "editModal";
            return Page();
        }

        user.Name       = EditInput.Name;
        user.Email      = EditInput.Email.ToLowerInvariant();
        user.Instrument = EditInput.Instrument;
        user.Role       = EditInput.Role;
        user.UpdatedAt  = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Medlem '{user.Name}' opdateret.";
        return Redirect("/intranet/admin/medlemmer");
    }

    // Toggle active/inactive
    public async Task<IActionResult> OnPostToggleActiveAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.IsActive  = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = user.IsActive
            ? $"Medlem '{user.Name}' genaktiveret."
            : $"Medlem '{user.Name}' deaktiveret.";
        return Redirect("/intranet/admin/medlemmer");
    }

    // Admin sets a new temporary password
    public async Task<IActionResult> OnPostResetPasswordAsync(int id, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            TempData["Error"] = "Adgangskoden skal være mindst 8 tegn.";
            return Redirect("/intranet/admin/medlemmer");
        }

        await _auth.SetPasswordAsync(id, newPassword);
        TempData["Success"] = "Adgangskode opdateret.";
        return Redirect("/intranet/admin/medlemmer");
    }

    public class CreateUserModel
    {
        [Required(ErrorMessage = "Navn er påkrævet")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-mail er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Instrument { get; set; }

        [Required]
        public UserRole Role { get; set; } = UserRole.Member;

        [Required(ErrorMessage = "Adgangskode er påkrævet")]
        [MinLength(8, ErrorMessage = "Adgangskoden skal være mindst 8 tegn")]
        public string Password { get; set; } = string.Empty;
    }

    public class EditUserModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Navn er påkrævet")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-mail er påkrævet")]
        [EmailAddress(ErrorMessage = "Ugyldig e-mailadresse")]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Instrument { get; set; }

        [Required]
        public UserRole Role { get; set; } = UserRole.Member;
    }
}
