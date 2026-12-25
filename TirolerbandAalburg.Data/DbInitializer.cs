using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;

namespace TirolerbandAalburg.Data;

public static class DbInitializer
{
    // TODO: Communicate this temporary password to all members out-of-band before first login.
    // Members should change it using "Glemt adgangskode" after first login.
    private const string TempPassword = "Tiroler2026!";

    public static async Task SeedAsync(AppDbContext db)
    {
        // Only seed if no users exist (idempotent)
        if (await db.Users.AnyAsync())
            return;

        var now = DateTime.UtcNow;
        var hash = BCrypt.Net.BCrypt.HashPassword(TempPassword, workFactor: 12);

        // TODO: Replace placeholder emails with real personal email addresses before go-live.
        // Placeholder emails follow the pattern firstname@tirolerbandaalburg.dk.
        var users = new List<User>
        {
            new()
            {
                Name = "Eske",
                Email = "eske@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Admin,
                Instrument = "Trommer",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Martin",
                Email = "martin@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Admin,
                Instrument = "Konferencier og horn",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Thomas",
                Email = "thomas@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Admin,
                Instrument = "Sang og Cornet",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Jonas",
                Email = "jonas@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Member,
                Instrument = "Cornet",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Silas",
                Email = "silas@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Member,
                Instrument = "Cornet",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Mads",
                Email = "mads@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Member,
                Instrument = "Euphonium",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Nikolaj",
                Email = "nikolaj@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Member,
                Instrument = "Euphonium",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Muggi",
                Email = "muggi@tirolerbandaalburg.dk",
                PasswordHash = hash,
                Role = UserRole.Member,
                Instrument = "Tuba",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        db.Users.AddRange(users);
        await db.SaveChangesAsync();
    }
}
