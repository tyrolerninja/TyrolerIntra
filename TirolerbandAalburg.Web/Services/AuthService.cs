using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Models;

namespace TirolerbandAalburg.Web.Services;

public class AuthService
{
    public const string SessionVersionClaim = "session_version";
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResetTokenExpiry = TimeSpan.FromHours(1);

    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordResetCooldown _resetCooldown;

    public AuthService(
        AppDbContext db,
        IEmailService email,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuthService> logger,
        PasswordResetCooldown resetCooldown)
    {
        _db = db;
        _email = email;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _resetCooldown = resetCooldown;
    }

    public enum LoginResult
    {
        Success,
        InvalidCredentials,
        AccountLocked,
        AccountInactive
    }

    public async Task<(LoginResult Result, User? User)> LoginAsync(string email, string password)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant());

        if (user == null)
        {
            // Prevent timing attacks: verify a dummy hash
            BCrypt.Net.BCrypt.Verify(password, "$2a$12$dummyhashtopreventtimingattacks0000000000000000000000");
            return (LoginResult.InvalidCredentials, null);
        }

        if (!user.IsActive)
            return (LoginResult.AccountInactive, null);

        // Check lockout
        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
            return (LoginResult.AccountLocked, null);

        // Reset stale lockout
        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value <= DateTime.UtcNow)
        {
            user.LockoutEnd = null;
            user.FailedLoginAttempts = 0;
        }

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                _logger.LogWarning("Account locked for {Email} after {Count} failed attempts", email, user.FailedLoginAttempts);
            }
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return (LoginResult.InvalidCredentials, null);
        }

        // Success
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return (LoginResult.Success, user);
    }

    public async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(SessionVersionClaim, user.SessionVersion)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No HttpContext available.");

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false }); // session cookie only
    }

    public async Task SignOutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("No HttpContext available.");

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public async Task InitiatePasswordResetAsync(string email, string baseUrl)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant() && u.IsActive);

        // Always return generic message — don't reveal if email exists
        if (user == null) return;

        if (!_resetCooldown.TryAcquire(user.Email)) return;

        // Invalidate previous unused tokens for this user
        var existingTokens = await _db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        _db.PasswordResetTokens.RemoveRange(existingTokens);

        var token = GenerateSecureToken();
        _db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            Token = token,
            ExpiresAt = DateTime.UtcNow.Add(ResetTokenExpiry)
        });
        await _db.SaveChangesAsync();

        var resetUrl = $"{baseUrl}/intranet/reset-password?token={Uri.EscapeDataString(token)}";
        await _email.SendPasswordResetAsync(user.Email, user.Name, resetUrl);
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword)
    {
        var resetToken = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t =>
                t.Token == token &&
                t.UsedAt == null &&
                t.ExpiresAt > DateTime.UtcNow);

        if (resetToken == null) return false;

        resetToken.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        resetToken.User.SessionVersion = Guid.NewGuid().ToString("N");
        resetToken.User.UpdatedAt = DateTime.UtcNow;
        resetToken.UsedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task SetPasswordAsync(int userId, string newPassword)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        user.SessionVersion = Guid.NewGuid().ToString("N");
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32); // 256 bits
        return Convert.ToBase64String(bytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
