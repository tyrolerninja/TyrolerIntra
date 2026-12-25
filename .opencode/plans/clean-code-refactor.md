# Clean Code Refactoring Plan

**Approved issues:** #3, #4, #5, #7, #8, #9, #10, #11, #12, #13, #14, #15, #16, #17, #19+20, #21, #22, #23, #24, #26, #27  
**Skipped:** #6 (GigService sync-list pattern), #18 (TODO/lorem ipsum in public Index.cshtml)

---

## Goal

Refactor the TirolerbandAalburg solution to eliminate the identified clean-code violations: duplicated markup, magic strings/numbers, bypassed model binding, direct DbContext access in PageModels, inconsistent date handling, a broken EF Join, invalid HTML, and repeated boilerplate. No behaviour changes.

---

## Current State Summary

| # | File(s) | Issue |
|---|---------|-------|
| 3 | `Pages/Intranet/Index.cshtml` | ~250 lines of gig-card markup copy-pasted verbatim in two loops |
| 4 | `Services/SmtpEmailService.cs` | `_baseUrl` hardcoded; SMTP config read on every `SendAsync` call |
| 5 | `Pages/Intranet/Admin/Assistenter.cshtml.cs` | `OnPostCreateAsync`/`OnPostEditAsync` read `Request.Form` directly, duplicate try/catch email validation |
| 7 | `Pages/Index.cshtml.cs` | Injects `AppDbContext` directly; musician query duplicated twice; magic `2` appears 6 times |
| 8 | `Pages/Intranet/Index.cshtml.cs` | `CurrentUserId` parse duplicated; LINQ lambda with multi-statement block |
| 9 | `Pages/Intranet/Gig.cshtml.cs` | `User.IsInRole("Admin")` check copy-pasted 8 times; magic string `"Admin"` throughout codebase |
| 10 | `Admin/Gigs/Edit.cshtml.cs` + `Create.cshtml.cs` | 16-property Gig↔GigFormModel mapping written out 4 times total |
| 11 | `Services/StubEmailService.cs` | Same `gigDate.ToString(...)` expression (with `new CultureInfo`) evaluated twice |
| 12 | `Services/AuthService.cs` | `LoginAsync` is 47 lines, 6 concerns; dummy hash is a magic literal; redundant `if`/`if` lockout chain |
| 13 | `Services/GigService.cs` + several Razor pages | `DateTime.Today` vs `DateTime.UtcNow` mixed for date comparisons |
| 14 | `Admin/Assistenter.cshtml.cs` | In-memory `.Join(_db.Gigs, ...)` — likely broken/full-table scan |
| 15 | `Pages/Intranet/Gig.cshtml` | Nested `<label>` inside `<label>` — invalid HTML |
| 16 | `Pages/Intranet/Index.cshtml.cs` | Redundant no-op `.Where(g => g.Date >= today)` after service already filtered |
| 17 | `Admin/Gigs/_GigForm.cshtml` | `new[] { "Privat+Trailer", "Minibus+Trailer", "Sprinter" }` inline magic string array in view |
| 19+20 | `site.css` + `intranet.css` | Duplicate `:root` variables + utility classes; magic `#96281B` instead of `--tba-red-dark` |
| 21 | `Login.cshtml`, `ForgotPassword.cshtml`, `ResetPassword.cshtml` | Three standalone HTML skeletons duplicating Bootstrap CDN links |
| 22 | `Program.cs` | Magic strings for policy name, role, and route paths |
| 23 | `Admin/Gigs/Edit.cshtml.cs` | Self-referencing `using` directive (same namespace as declaration) |
| 24 | `Data/Models/User.cs`, `Message.cs` | `= 0` and `= false` redundant default initializers |
| 26 | `Services/GigService.cs` | `GetIntranetDashboardGigsAsync` is dead code (never called) |
| 27 | `Pages/Intranet/Gig.cshtml.cs` | Injects `AppDbContext` directly; duplicates `GigService.GetAllActiveMembersAsync()` |

---

## Proposed Changes (ordered by dependency)

### Step 1 — Introduce `AppConstants` class (prerequisite for #9, #22)

**New file:** `TirolerbandAalburg.Web/AppConstants.cs`

```csharp
namespace TirolerbandAalburg.Web;

public static class AppConstants
{
    public static class Roles
    {
        public const string Admin = "Admin";
    }

    public static class Policies
    {
        public const string AdminOnly = "AdminOnly";
    }

    public static class Routes
    {
        public const string Login         = "/intranet/login";
        public const string Logout        = "/intranet/logout";
        public const string ForgotPassword = "/intranet/forgot-password";
    }
}
```

---

### Step 2 — `Program.cs`: replace magic strings (#22)

Replace all magic string literals with the constants from Step 1.

**File:** `TirolerbandAalburg.Web/Program.cs`

| Before | After |
|--------|-------|
| `options.LoginPath = "/intranet/login"` | `options.LoginPath = AppConstants.Routes.Login` |
| `options.LogoutPath = "/intranet/logout"` | `options.LogoutPath = AppConstants.Routes.Logout` |
| `options.AccessDeniedPath = "/intranet/login"` | `options.AccessDeniedPath = AppConstants.Routes.Login` |
| `options.AddPolicy("AdminOnly", ...)` | `options.AddPolicy(AppConstants.Policies.AdminOnly, ...)` |
| `.RequireRole("Admin")` | `.RequireRole(AppConstants.Roles.Admin)` |
| `.AuthorizeFolder("/Intranet/Admin", "AdminOnly")` | `.AuthorizeFolder("/Intranet/Admin", AppConstants.Policies.AdminOnly)` |

---

### Step 3 — `Gig.cshtml.cs`: replace 8× inline role check + remove direct DbContext (#9, #27)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Gig.cshtml.cs`

3a. Remove `AppDbContext _db` injection and the `using TirolerbandAalburg.Data` / `using Microsoft.EntityFrameworkCore` directives.

3b. In `OnGetAsync`, replace:
```csharp
AllActiveMembers = await _db.Users.Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync();
AllAssistants = await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
```
with:
```csharp
AllActiveMembers = await _gigService.GetAllActiveMembersAsync();
AllAssistants = await _gigService.GetAllAssistantsAsync();
```

> **Note:** `GetAllAssistantsAsync` does not yet exist. Add it to `GigService` in this step:
> ```csharp
> public async Task<List<Assistant>> GetAllAssistantsAsync()
>     => await _db.Assistants.OrderBy(a => a.Name).ToListAsync();
> ```

3c. Replace every:
```csharp
if (!User.IsInRole("Admin")) return Forbid();
```
with:
```csharp
if (!User.IsInRole(AppConstants.Roles.Admin)) return Forbid();
```
(8 occurrences: `OnPostStatusAsync`, `OnPostDeadlineAsync`, `OnPostAdminRsvpAsync`, `OnPostAssistantsAsync`, `OnPostRemindersAsync`, `OnPostDeleteAsync`, `OnPostDriversAsync`, `OnPostTransportAsync`, `OnPostAutoAcceptAsync`)

Also replace `User.IsInRole("Admin")` in `OnGetAsync`:
```csharp
IsAdmin = User.IsInRole(AppConstants.Roles.Admin);
```

---

### Step 4 — `AuthService.cs`: extract dummy hash constant + split `LoginAsync` + simplify lockout check (#12)

**File:** `TirolerbandAalburg.Web/Services/AuthService.cs`

4a. Add a private constant for the dummy hash:
```csharp
private const string TimingAttackDummyHash =
    "$2a$12$dummyhashtopreventtimingattacks0000000000000000000000";
```
Replace the inline literal on line 50 with `TimingAttackDummyHash`.

4b. Simplify the redundant lockout `if`/`if` block (lines 58–66) into a single `if`/`else`:
```csharp
if (user.LockoutEnd.HasValue)
{
    if (user.LockoutEnd.Value > DateTime.UtcNow)
        return (LoginResult.AccountLocked, null);

    // Lockout expired — clear it
    user.LockoutEnd = null;
    user.FailedLoginAttempts = 0;
}
```

4c. Extract the failed-attempt tracking into a private helper:
```csharp
private async Task RecordFailedAttemptAsync(User user, string email)
{
    user.FailedLoginAttempts++;
    if (user.FailedLoginAttempts >= MaxFailedAttempts)
    {
        user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
        _logger.LogWarning("Account locked for {Email} after {Count} failed attempts",
            email, user.FailedLoginAttempts);
    }
    user.UpdatedAt = DateTime.UtcNow;
    await _db.SaveChangesAsync();
}
```
Replace the inline block in `LoginAsync` (lines 70–78) with `await RecordFailedAttemptAsync(user, email);`.

4d. Extract the success cleanup into a private helper:
```csharp
private async Task RecordSuccessfulLoginAsync(User user)
{
    user.FailedLoginAttempts = 0;
    user.LockoutEnd = null;
    user.UpdatedAt = DateTime.UtcNow;
    await _db.SaveChangesAsync();
}
```
Replace lines 82–85 with `await RecordSuccessfulLoginAsync(user);`.

---

### Step 5 — `GigService.cs`: remove dead method + fix `DateTime` inconsistency (#13, #26)

**File:** `TirolerbandAalburg.Web/Services/GigService.cs`

5a. Delete the entire `GetIntranetDashboardGigsAsync` method (lines 42–52).

5b. The `UpdateMemberRsvpAsync` and `AutoAcceptAfterDeadlineAsync` methods use `DateTime.UtcNow` with `.ToUniversalTime()` for deadline enforcement (which is correct — UTC for DB comparisons). Leave those as-is.

5c. The callers in Razor pages (`Index.cshtml` line 42 and `Gig.cshtml` line 8) use `DateOnly.FromDateTime(DateTime.UtcNow)` for "is the deadline passed?" display logic. Change all these to `DateOnly.FromDateTime(DateTime.Today)` to match the service's date-query convention (which already uses `DateTime.Today`). Affected locations:
- `Pages/Intranet/Index.cshtml` line 42: `DateOnly.FromDateTime(DateTime.UtcNow)` → `DateOnly.FromDateTime(DateTime.Today)`
- `Pages/Intranet/Index.cshtml` line 276: same
- `Pages/Intranet/Gig.cshtml` line 8: same

---

### Step 6 — `Intranet/Index.cshtml.cs`: deduplicate `CurrentUserId` + fix no-op Where + extract predicate (#8, #16)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Index.cshtml.cs`

6a. Add a private helper method:
```csharp
private int GetCurrentUserId()
    => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
```

6b. Replace both inline `int.Parse(User.FindFirstValue(...) ?? "0")` calls (lines 23 and 38) with `GetCurrentUserId()`.

6c. Extract the pending-RSVP predicate:
```csharp
private bool HasPendingRsvp(Gig gig, int userId)
{
    var myRsvp = gig.GigMembers.FirstOrDefault(gm => gm.UserId == userId);
    return myRsvp == null || myRsvp.RsvpStatus == RsvpStatus.NoResponse;
}
```

6d. Replace the multi-statement LINQ lambda (lines 29–32):
```csharp
PendingRsvpGigs = allGigs
    .Where(g => HasPendingRsvp(g, CurrentUserId))
    .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
    .ToList();
```

6e. Remove the redundant `.Where(g => g.Date >= today)` from line 28 (service already guarantees future gigs). Also remove the now-unused `var today` local variable if it's no longer referenced:
```csharp
// Before:
var today = DateOnly.FromDateTime(DateTime.Today);
NextGigs = allGigs.Where(g => g.Date >= today).OrderBy(g => g.Date).ThenBy(g => g.StartTime).Take(2).ToList();

// After:
NextGigs = allGigs.OrderBy(g => g.Date).ThenBy(g => g.StartTime).Take(2).ToList();
```

---

### Step 7 — `Pages/Index.cshtml.cs`: remove direct DbContext, deduplicate musician query, extract constant (#7)

**File:** `TirolerbandAalburg.Web/Pages/Index.cshtml.cs`

7a. Add a named constant:
```csharp
private const int FeaturedGigCount = 2;
```

7b. Replace all 6 occurrences of the magic `2` in `GetPublicUpcomingGigsAsync(2)` and `GetPublicRemainingGigsAsync(2)` with `FeaturedGigCount`.

7c. Remove the `AppDbContext _db` field and constructor parameter (and corresponding `using` for `TirolerbandAalburg.Data` and `Microsoft.EntityFrameworkCore` if they become unused).

7d. In `OnGetAsync` (line 40–43), replace the direct `_db.Users` query with:
```csharp
Musicians = await _gigService.GetAllActiveMembersAsync();
```

7e. In `OnPostBookingAsync` (line 94), replace the duplicate `_db.Users` query the same way.

7f. Remove `ViewData["Musicians"] = Musicians;` on lines 44 and 95 if those `ViewData` entries are not actually consumed in the `.cshtml` view (check `Pages/Index.cshtml` — if `Musicians` is accessed directly via `Model.Musicians` then the ViewData assignments are dead). If they are consumed via ViewData, keep them but route through the service.

---

### Step 8 — `Assistenter.cshtml.cs`: use model binding, fix EF Join, remove duplicated validation (#5, #14)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Admin/Assistenter.cshtml.cs`

8a. `OnPostCreateAsync`: Replace all `Request.Form["CreateInput.X"]` reads with the already-declared `CreateInput` model-bound properties. Add `if (!ModelState.IsValid)` check at the top (this replaces the manual name check AND the try/catch email validation, since `[Required]` and `[EmailAddress]` attributes are already present on `AssistantFormModel`). Full rewrite:

```csharp
public async Task<IActionResult> OnPostCreateAsync()
{
    if (!ModelState.IsValid)
    {
        // Collect first error and surface via TempData for the redirect pattern
        var error = ModelState.Values
            .SelectMany(v => v.Errors)
            .FirstOrDefault()?.ErrorMessage ?? "Ugyldige oplysninger.";
        TempData["Error"] = error;
        return Redirect("/intranet/admin/assistenter");
    }

    _db.Assistants.Add(new Assistant
    {
        Name       = CreateInput.Name.Trim(),
        Instrument = string.IsNullOrWhiteSpace(CreateInput.Instrument) ? null : CreateInput.Instrument.Trim(),
        Phone      = string.IsNullOrWhiteSpace(CreateInput.Phone) ? null : CreateInput.Phone.Trim(),
        Email      = string.IsNullOrWhiteSpace(CreateInput.Email) ? null : CreateInput.Email!.Trim(),
        CreatedAt  = DateTime.UtcNow
    });
    await _db.SaveChangesAsync();

    TempData["Success"] = $"Assistent '{CreateInput.Name.Trim()}' oprettet.";
    return Redirect("/intranet/admin/assistenter");
}
```

8b. `OnPostEditAsync`: Same pattern — replace `Request.Form["EditInput.X"]` reads with `EditInput.*`. Remove try/catch email validation. Add `if (!ModelState.IsValid)` guard.

8c. `OnPostDeleteAsync`: Replace the in-memory Join (lines 119–121) with a proper EF Core query:
```csharp
var today = DateOnly.FromDateTime(DateTime.Today);
var hasFutureGig = await _db.Gigs
    .Where(g => g.GigAssistants.Any(ga => ga.AssistantId == id) && g.Date >= today)
    .AnyAsync();
```
Remove the `Include(a => a.GigAssistants)` from the assistant load since it's no longer needed for this check (the assistant is only needed for its `Name`). Load it with `.FindAsync(id)` instead:
```csharp
var asst = await _db.Assistants.FindAsync(id);
if (asst == null) return NotFound();

var today = DateOnly.FromDateTime(DateTime.Today);
var hasFutureGig = await _db.Gigs
    .Where(g => g.GigAssistants.Any(ga => ga.AssistantId == id) && g.Date >= today)
    .AnyAsync();
```

---

### Step 9 — `GigFormModel`: add `FromGig` and `ApplyTo` mapping methods (#10)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Admin/Gigs/Create.cshtml.cs`  
(The `GigFormModel` class lives here at lines 65–113.)

9a. Add a static factory method to `GigFormModel`:
```csharp
public static async Task<GigFormModel> FromGigAsync(Gig gig, GigService gigService)
{
    return new GigFormModel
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
        AllMembers        = await gigService.GetAllActiveMembersAsync()
    };
}
```

9b. Add an `ApplyTo` instance method:
```csharp
public void ApplyTo(Gig gig)
{
    gig.Date              = Date;
    gig.StartTime         = StartTime;
    gig.EndTime           = EndTime;
    gig.LoadInTime        = LoadInTime;
    gig.SoundCheckTime    = SoundCheckTime;
    gig.MeetingTime       = MeetingTime;
    gig.MeetingLocation   = MeetingLocation;
    gig.VenueName         = VenueName;
    gig.VenueAddress      = VenueAddress;
    gig.EventType         = EventType;
    gig.ContactPerson     = ContactPerson;
    gig.ContactPhone      = ContactPhone;
    gig.ContactEmail      = ContactEmail;
    gig.PaymentDKK        = PaymentDKK;
    gig.PublicDescription = PublicDescription;
    gig.InternalNotes     = InternalNotes;
    gig.Status            = Status;
    gig.Transport         = Transport;
    gig.CleanerId         = CleanerId;
}
```

9c. Update `Edit.cshtml.cs` `OnGetAsync` to use the factory:
```csharp
Input = await CreateModel.GigFormModel.FromGigAsync(gig, _gigService);
```
(Remove the 22-line inline initializer.)

9d. Update `Edit.cshtml.cs` `OnPostAsync` to use `ApplyTo`:
```csharp
Input.ApplyTo(gig);
await _gigService.UpdateGigAsync(gig);
```
(Remove the 19-line inline property-copy block.)

9e. Update `Create.cshtml.cs` `OnPostAsync` to use `ApplyTo` on a new `Gig` instance:
```csharp
var gig = new Data.Models.Gig { CreatedById = createdById };
Input.ApplyTo(gig);
var created = await _gigService.CreateGigAsync(gig);
```
(Remove the 22-line inline object initializer.)

---

### Step 10 — `SmtpEmailService.cs`: read config once in constructor (#4)

**File:** `TirolerbandAalburg.Web/Services/SmtpEmailService.cs`

10a. Add fields for SMTP settings and move config reading to the constructor:
```csharp
private readonly string _smtpHost;
private readonly int _smtpPort;
private readonly bool _smtpEnableSsl;
private readonly string _smtpUsername;
private readonly string _smtpPassword;
```

In the constructor, after the existing field assignments:
```csharp
_smtpHost      = config["Smtp:Host"] ?? throw new InvalidOperationException("Smtp:Host is not configured.");
_smtpPort      = int.Parse(config["Smtp:Port"] ?? "587");
_smtpEnableSsl = bool.Parse(config["Smtp:EnableSsl"] ?? "true");
_smtpUsername  = config["Smtp:Username"] ?? string.Empty;
_smtpPassword  = config["Smtp:Password"] ?? string.Empty;
_baseUrl       = config["AppBaseUrl"] ?? "https://www.tirolerbandaalburg.dk";
```

> Note: `AppBaseUrl` is consistent with what `ForgotPassword.cshtml.cs` already uses. Remove the `_config` field entirely (no longer needed after construction — removes the temptation to call `_config[...]` again at runtime).

10b. Update `SendAsync` to use the pre-read fields (replace lines 96–100):
```csharp
using var client = new SmtpClient(_smtpHost, _smtpPort)
{
    EnableSsl = _smtpEnableSsl,
    Credentials = new NetworkCredential(_smtpUsername, _smtpPassword),
    DeliveryMethod = SmtpDeliveryMethod.Network
};
```

---

### Step 11 — `StubEmailService.cs`: cache formatted date string (#11)

**File:** `TirolerbandAalburg.Web/Services/StubEmailService.cs`

In `SendRsvpReminderAsync`, replace the two repeated `gigDate.ToString(...)` expressions with a single local variable:
```csharp
var da = new System.Globalization.CultureInfo("da-DK");
var dateStr = gigDate.ToString("d. MMMM yyyy", da);
_logger.LogInformation(
    "[STUB EMAIL] RSVP reminder\nTo: {Name} <{Email}>\n...\n{Venue} den {Date}...",
    toName, toEmail, venueName, dateStr, venueName, dateStr);
```

---

### Step 12 — Transport types: introduce domain constant (#17)

**New location:** `TirolerbandAalburg.Data/Models/Gig.cs` (or a new small static class in the Data project)

Add a nested static class or a `static readonly` list:
```csharp
// In TirolerbandAalburg.Data (e.g. a new file TransportTypes.cs or inside Gig.cs)
public static class TransportTypes
{
    public static readonly IReadOnlyList<string> All =
        new[] { "Privat+Trailer", "Minibus+Trailer", "Sprinter" };
}
```

Update `_GigForm.cshtml` line 143:
```cshtml
@foreach (var t in TirolerbandAalburg.Data.TransportTypes.All)
```
(Or add a `@using TirolerbandAalburg.Data` to the top of the partial.)

---

### Step 13 — Extract `_LoginLayout.cshtml` (#21)

**New file:** `TirolerbandAalburg.Web/Pages/Intranet/Shared/_LoginLayout.cshtml`

```html
<!DOCTYPE html>
<html lang="da">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <meta name="robots" content="noindex, nofollow" />
    <title>@ViewData["Title"] – TBA Intranet</title>
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css"
          integrity="sha384-QWTKZyjpPEjISv5WaRU9OFeRpok6YctnYmDr5pNlyT2bRjXh0JMhjY6hW+ALEwIH" crossorigin="anonymous" />
    <link rel="stylesheet" href="~/css/intranet.css" asp-append-version="true" />
</head>
<body>
@RenderBody()
<script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"
        integrity="sha384-YvpcrYf0tY3lHB60NNkmXc4s9bIOgUxi8T/jzmGf3B9sHDz61kqDMGFe5LVmMFY" crossorigin="anonymous"></script>
</body>
</html>
```

Update `Login.cshtml`, `ForgotPassword.cshtml`, and `ResetPassword.cshtml`:
- Remove `Layout = null;`
- Remove the entire `<!DOCTYPE html>` … `</html>` wrapper
- Add `Layout = "_LoginLayout";` in the `@{ }` block

---

### Step 14 — CSS: deduplicate variables and fix magic hex (#19, #20)

**File:** `TirolerbandAalburg.Web/wwwroot/css/intranet.css`

14a. Remove the entire `:root { ... }` block (lines 6–12) — it is a subset of `site.css`'s `:root`. The intranet layout (`_IntranetLayout.cshtml`) already loads `site.css` first, so the variables will be available. 

> Verify first: open `_IntranetLayout.cshtml` and confirm it links `site.css`. If it only links `intranet.css`, also link `site.css` there, then remove the duplicate `:root`.

14b. Remove the duplicate `.text-green` and `.text-red` utilities from `intranet.css` lines 266–267 (they are already defined in `site.css` lines 383–384 and will be available once the `:root` duplication is resolved).

14c. Replace magic `#96281B` with the CSS variable in two places:
- Line 121: `.btn-rsvp-decline:hover { background: var(--tba-red-dark); color: #fff; }`
- Line 271: `.btn-tba-red:hover { background: var(--tba-red-dark); color: #fff; }`

---

### Step 15 — `Gig.cshtml`: fix nested `<label>` (#15)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Gig.cshtml` line 120

Change:
```html
<label class="detail-item"><label>Offentlig beskrivelse</label></label>
```
to:
```html
<div class="detail-item"><label>Offentlig beskrivelse</label></div>
```

---

### Step 16 — Extract `_GigCard.cshtml` partial (#3)

**New file:** `TirolerbandAalburg.Web/Pages/Intranet/Shared/_GigCard.cshtml`

The partial needs a view model. There are two options:

**Option A (simple, recommended):** Pass a named tuple or a small record as the model. Since Razor partials with complex typed models can be awkward, use a dedicated view model class.

**New class** (e.g., inline in the partial's `.cs` or a separate file):
```csharp
// TirolerbandAalburg.Web/Pages/Intranet/GigCardViewModel.cs
namespace TirolerbandAalburg.Web.Pages.Intranet;

public class GigCardViewModel
{
    public required Gig Gig { get; init; }
    public required List<User> AllMembers { get; init; }
    public int CurrentUserId { get; init; }
    public bool IsAdmin { get; init; }
}
```

The partial `_GigCard.cshtml`:
```cshtml
@model TirolerbandAalburg.Web.Pages.Intranet.GigCardViewModel
@using System.Globalization
@using TirolerbandAalburg.Data.Enums
@using TirolerbandAalburg.Web.Helpers
@{
    var gig = Model.Gig;
    var da = new CultureInfo("da-DK");
    var myRsvp = gig.GigMembers.FirstOrDefault(gm => gm.UserId == Model.CurrentUserId);
    var deadlinePassed = gig.RsvpDeadline.HasValue && DateOnly.FromDateTime(DateTime.Today) > gig.RsvpDeadline.Value;
    var accepted = gig.GigMembers.Count(gm => gm.RsvpStatus == RsvpStatus.Accepted);
    var declined = gig.GigMembers.Count(gm => gm.RsvpStatus == RsvpStatus.Declined);
    var pending  = Model.AllMembers.Count - accepted - declined;
}
```
…followed by the single copy of the gig-card markup (lines 47–262 from `Index.cshtml`).

In `Index.cshtml`, replace both inner markup blocks with:
```cshtml
@foreach (var gig in Model.PendingRsvpGigs)
{
    await Html.RenderPartialAsync("_GigCard", new GigCardViewModel
    {
        Gig = gig,
        AllMembers = Model.AllMembers,
        CurrentUserId = Model.CurrentUserId,
        IsAdmin = Model.IsAdmin
    });
}
```
and the same for `Model.NextGigs`.

> The partial also needs `@Html.AntiForgeryToken()` inside each RSVP form. Because `IHtmlHelper` already handles this correctly inside partial views, the existing `@Html.AntiForgeryToken()` calls in the markup will work without change.

---

### Step 17 — `Edit.cshtml.cs`: remove self-referencing `using` (#23)

**File:** `TirolerbandAalburg.Web/Pages/Intranet/Admin/Gigs/Edit.cshtml.cs` line 3

Remove:
```csharp
using TirolerbandAalburg.Web.Pages.Intranet.Admin.Gigs;
```

---

### Step 18 — `User.cs` and `Message.cs`: remove redundant initializers (#24)

**File:** `TirolerbandAalburg.Data/Models/User.cs` line 14

Change:
```csharp
public int FailedLoginAttempts { get; set; } = 0;
```
to:
```csharp
public int FailedLoginAttempts { get; set; }
```

**File:** `TirolerbandAalburg.Data/Models/Message.cs` line 12

Change:
```csharp
public bool IsDeleted { get; set; } = false;
```
to:
```csharp
public bool IsDeleted { get; set; }
```

---

## Execution Order

To minimise compilation errors between steps, apply in this order:

1. Step 1 (AppConstants) — no dependencies
2. Step 2 (Program.cs) — needs Step 1
3. Step 12 (TransportTypes constant) — no dependencies, referenced in Step 16
4. Step 9a–b (GigFormModel factory/apply methods) — no dependencies
5. Step 10 (SmtpEmailService) — no dependencies
6. Step 11 (StubEmailService) — no dependencies
7. Step 18 (trivial model cleanups) — no dependencies
8. Step 17 (remove self-referencing using) — no dependencies
9. Step 4 (AuthService) — no dependencies
10. Step 5 (GigService: delete dead method + no DateTime change needed in service itself)
11. Step 3 (Gig.cshtml.cs: inject via service + role constant) — needs Steps 1 and 10 (GigService.GetAllAssistantsAsync)
12. Step 6 (Intranet/Index.cshtml.cs) — no dependencies
13. Step 13 (DateTime fix in views: Index.cshtml lines 42/276, Gig.cshtml line 8)
14. Step 7 (Index.cshtml.cs: remove DB, magic number) — needs GigService (already available)
15. Step 8 (Assistenter.cshtml.cs: model binding + EF fix) — no dependencies
16. Step 9c–e (Edit/Create use new factory/apply) — needs Step 9a–b
17. Step 15 (Gig.cshtml: nested label) — no dependencies
18. Step 14 (CSS deduplication) — check _IntranetLayout.cshtml first
19. Step 13 (\_LoginLayout.cshtml) — no dependencies
20. Step 16 (\_GigCard partial) — needs Step 13 (DateTime fix already done)

---

## Risks and Open Questions

1. **`_IntranetLayout.cshtml` loads `site.css`?**  
   Before removing the `:root` block from `intranet.css` (Step 14), verify that `_IntranetLayout.cshtml` already links `site.css`. If it doesn't, add `<link rel="stylesheet" href="~/css/site.css" />` before `intranet.css`. Otherwise removing the `:root` block will break all `--tba-green` variable references in the intranet.

2. **`ViewData["Musicians"]` in `Index.cshtml`**  
   Step 7f says to remove it if unused. Quickly check `Pages/Index.cshtml` — if the template only uses `@Model.Musicians` and never `ViewData["Musicians"]`, both `ViewData["Musicians"] = Musicians` lines (44 and 95) are dead and should be removed.

3. **`_GigCard.cshtml` partial and anti-forgery**  
   The RSVP `<form>` tags in the partial contain `@Html.AntiForgeryToken()`. Razor partial views inherit the `IHtmlHelper` context, so anti-forgery tokens will be generated correctly. This is standard behaviour — no issue expected.

4. **`GigFormModel.FromGigAsync` is async but `GigFormModel` is a plain class**  
   An async static factory method on a data-shape class is slightly unusual but clean C#. If the team prefers, the `AllMembers` population can be left outside the factory (passed in as a parameter), making it a synchronous factory. Either approach is valid.

5. **Model-binding redirect pattern in `Assistenter`**  
   The page uses `Redirect(...)` after every POST (PRG pattern), which means `ModelState` is lost between requests. The approved fix (Step 8a) surfaces the first validation error via `TempData["Error"]` before redirecting — this preserves the existing UX. If a full inline validation display (no redirect) is preferred, the page would need a different architecture. Current approach is simplest.

6. **`Intranet/Index.cshtml` line 42 and line 276**  
   After Step 13 changes these to `DateTime.Today`, the `var today` local in `Index.cshtml.cs` (which Step 6 removes) is no longer needed in the view either — but the view computes `deadlinePassed` locally in the markup, not from the model, so no PageModel change is required here.
