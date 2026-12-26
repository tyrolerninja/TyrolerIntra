using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// ── Authentication ────────────────────────────────────────────────────────────
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/intranet/login";
        options.LogoutPath = "/intranet/logout";
        options.AccessDeniedPath = "/intranet/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.Name = "TBAIntranet";
        // Session cookie — expires when browser closes
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = async context =>
        {
            var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var sessionVersion = context.Principal?.FindFirstValue(AuthService.SessionVersionClaim);
            if (!int.TryParse(userIdClaim, out var userId) || string.IsNullOrEmpty(sessionVersion))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var valid = await db.Users.AsNoTracking().AnyAsync(user =>
                user.Id == userId && user.IsActive && user.SessionVersion == sessionVersion);
            if (!valid)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<GigService>();

// Email uses the SMTP server configured for the current environment.
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PasswordResetCooldown>();

// ── Razor Pages ───────────────────────────────────────────────────────────────
builder.Services.AddRazorPages(options =>
{
    // All intranet pages require authentication by default
    options.Conventions.AuthorizeFolder("/Intranet");
    // Public intranet pages
    options.Conventions.AllowAnonymousToPage("/Intranet/Login");
    options.Conventions.AllowAnonymousToPage("/Intranet/ForgotPassword");
    options.Conventions.AllowAnonymousToPage("/Intranet/ResetPassword");
    // Admin-only pages
    options.Conventions.AuthorizeFolder("/Intranet/Admin", "AdminOnly");
});

var app = builder.Build();

// ── Middleware ────────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

// ── Database init ─────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbInitializer.SeedAsync(db);
}

app.Run();
