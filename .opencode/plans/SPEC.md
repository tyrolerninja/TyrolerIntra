# Tirolerband Aalburg – Project Specification

**Version:** 2.0  
**Date:** 2026-07-12  
**Language:** Danish (UI) / English (code)

---

## 1. Project Overview

A web presence for the Danish Tyrolean band **Tirolerband Aalburg**, consisting of:

1. **Public-facing website** – for fans, bookers, and promoters.
2. **Member intranet** – for band members to manage gigs, RSVPs, and eventually messages/meeting minutes.

Both are served from a **single ASP.NET Razor Pages application** with route-based separation (`/intranet/*` protected by authentication middleware).

---

## 2. Technology Stack

| Concern | Choice | Notes |
|---|---|---|
| Framework | ASP.NET Razor Pages (.NET 8) | |
| ORM | Entity Framework Core 8 + Pomelo MySQL provider | |
| Database | MySQL | |
| CSS framework | Bootstrap 5 | |
| Authentication | ASP.NET Cookie Authentication | No Identity framework |
| Email | SMTP | |
| Hosting | Azure App Service | |

### Solution Structure

```
TirolerbandAalburg.sln
├── TirolerbandAalburg.Web/       ← Razor Pages app (main project)
│   ├── Pages/
│   │   ├── Index.cshtml          ← Public site (single page)
│   │   └── Intranet/             ← Intranet pages (auth-protected)
│   ├── wwwroot/
│   └── ...
└── TirolerbandAalburg.Data/      ← EF Core models, DbContext, migrations
    ├── Models/
    ├── Enums/
    ├── Migrations/
    └── AppDbContext.cs
```

---

## 3. Hosting & Deployment Constraints

- **Platform:** Azure App Service.
- **HTTPS:** Enforced via HTTPS redirect middleware + HSTS.
- **Background tasks:** Not available. No hosted services, no scheduled jobs.
- **URL structure:** Public site at root `/`, intranet at `/intranet/`.

### Configuration

- `appsettings.json` – base config (defaults, structure only, no secrets).
- `appsettings.Development.json` – local development values. **Excluded from git**.
- `appsettings.Production.json` – production values (connection string, SMTP, email targets). **Excluded from git**.
- `.gitignore` must exclude `appsettings.Development.json` and `appsettings.Production.json`.

---

## 4. Database Schema

### 4.1 Users

```sql
Users
- Id             INT PK AUTO_INCREMENT
- Name           VARCHAR(100) NOT NULL
- Email          VARCHAR(150) NOT NULL UNIQUE
- PasswordHash   VARCHAR(256) NOT NULL       -- BCrypt hash
- Role           ENUM('Admin','Member') NOT NULL
- Instrument     VARCHAR(100) NULL
- IsActive       BOOLEAN NOT NULL DEFAULT TRUE
- FailedLoginAttempts INT NOT NULL DEFAULT 0
- LockoutEnd     DATETIME NULL               -- NULL = not locked
- CreatedAt      DATETIME NOT NULL
- UpdatedAt      DATETIME NOT NULL
```

**Notes:**
- No ASP.NET Identity. Custom BCrypt-based authentication.
- Admins are also band members; Role determines intranet privileges only.
- Soft-delete: `IsActive = FALSE` prevents login but preserves history.
- Account lockout: 5 consecutive failures locks the account for 15 minutes.

### 4.2 Gigs

```sql
Gigs
- Id                INT PK AUTO_INCREMENT
- Date              DATE NOT NULL
- MeetingTime       TIME NULL               -- Time band members meet
- MeetingLocation   VARCHAR(200) NULL       -- Where band members meet
- LoadInTime        TIME NULL               -- When equipment load-in starts
- SoundCheckTime    TIME NULL               -- When sound check starts
- StartTime         TIME NOT NULL           -- When performance starts
- EndTime           TIME NULL               -- When performance ends
- VenueName         VARCHAR(200) NOT NULL
- VenueAddress      VARCHAR(300) NULL
- EventType         ENUM('Festivaloptræden','Privat fest','Firmafest',
                          'Byfest','Markedsoptræden','Anden') NOT NULL
- ContactPerson     VARCHAR(100) NULL
- ContactPhone      VARCHAR(50) NULL
- ContactEmail      VARCHAR(150) NULL
- PaymentDKK        DECIMAL(10,2) NULL       -- Amount in DKK, admin-only
- PublicDescription TEXT NULL                -- Visible on public site
- InternalNotes     TEXT NULL                -- Intranet only
- Status            ENUM('Request','ContractSent','Confirmed','Cancelled') NOT NULL DEFAULT 'Request'
- RsvpDeadline      DATE NULL               -- DateOnly, end of day assumed (23:59:59 UTC)
- Transport         VARCHAR(50) NULL        -- 'Privat+Trailer', 'Minibus+Trailer', 'Sprinter', or empty
- CleanerId         INT NULL FK → Users.Id  -- Designated bus cleaner, only relevant for Sprinter
- CreatedById       INT NOT NULL FK → Users.Id
- CreatedAt         DATETIME NOT NULL
- UpdatedAt         DATETIME NOT NULL
```

**Time order:** Meeting → Load-in → Sound Check → Start → End

**Transport:**
- `Transport` field stores the transport type: "Privat+Trailer", "Minibus+Trailer", "Sprinter", or empty.
- `CleanerId` references a User who is responsible for cleaning the bus after the gig. Only relevant when Transport is "Sprinter".
- Drivers are stored in the `GigDrivers` join table (one or more members can be designated drivers).

### 4.3 GigMembers (join table: Member RSVP)

```sql
GigMembers
- GigId         INT PK FK → Gigs.Id
- UserId        INT PK FK → Users.Id
- RsvpStatus    ENUM('NoResponse','Accepted','Declined') NOT NULL DEFAULT 'NoResponse'
- RsvpUpdatedAt DATETIME NULL
```

**Notes:**
- Members self-enroll by RSVPing to a gig. No admin assignment required.
- When a member first RSVPs, a GigMember record is auto-created with `RsvpStatus = 'NoResponse'`.
- Default RSVP response is "Mangler svar" (NoResponse). Members can only accept or decline.
- Once the `RsvpDeadline` (end of day) has passed, members cannot change their RSVP.
- Admins can update any member's `RsvpStatus` regardless of deadline.
- After RSVP deadline passes, all members who have not actively declined are automatically accepted via `AutoAcceptAfterDeadlineAsync`.

### 4.4 GigDrivers (join table: Designated drivers)

```sql
GigDrivers
- GigId     INT PK FK → Gigs.Id
- UserId    INT PK FK → Users.Id
```

**Notes:** One or more members can be designated as drivers for a gig.

### 4.5 Assistants (master list)

```sql
Assistants
- Id            INT PK AUTO_INCREMENT
- Name          VARCHAR(100) NOT NULL
- Instrument    VARCHAR(100) NULL
- Phone         VARCHAR(50) NULL
- Email         VARCHAR(150) NULL
- CreatedAt     DATETIME NOT NULL
```

### 4.6 GigAssistants (join table: Assistants on a gig)

```sql
GigAssistants
- GigId         INT PK FK → Gigs.Id
- AssistantId   INT PK FK → Assistants.Id
```

### 4.7 PasswordResetTokens

```sql
PasswordResetTokens
- Id            INT PK AUTO_INCREMENT
- UserId        INT NOT NULL FK → Users.Id
- Token         VARCHAR(256) NOT NULL UNIQUE  -- Secure random token
- ExpiresAt     DATETIME NOT NULL
- UsedAt        DATETIME NULL
```

**Notes:** Tokens expire after 1 hour. Single-use (UsedAt set on consumption).

### 4.8 Future: Messages

```sql
Messages
- Id            INT PK AUTO_INCREMENT
- SenderId      INT NOT NULL FK → Users.Id
- Subject       VARCHAR(200) NULL
- Body          TEXT NOT NULL
- SentAt        DATETIME NOT NULL
- IsDeleted     BOOLEAN NOT NULL DEFAULT FALSE
```

*(No UI in v1. Table scaffolded for future use.)*

### 4.9 Future: MeetingMinutes

```sql
MeetingMinutes
- Id            INT PK AUTO_INCREMENT
- MeetingDate   DATE NOT NULL
- Title         VARCHAR(200) NOT NULL
- Content       TEXT NOT NULL
- CreatedById   INT NOT NULL FK → Users.Id
- CreatedAt     DATETIME NOT NULL
- UpdatedAt     DATETIME NOT NULL
```

*(No UI in v1. Table scaffolded for future use.)*

---

## 5. Authentication & Authorization

### Login Flow
- Form-based login: email + password.
- BCrypt password verification.
- On 5 consecutive failures: `LockoutEnd = NOW() + 15 minutes`. User sees a message: *"Din konto er midlertidigt låst. Prøv igen om 15 minutter."*
- Successful login: `FailedLoginAttempts = 0`, `LockoutEnd = NULL`.
- ASP.NET Cookie Authentication. Cookie expires when browser closes (session cookie). No "remember me".

### Password Reset
1. User clicks "Glemt adgangskode" on login page and enters email.
2. If email exists, generate secure random token, store in `PasswordResetTokens`, send email with link.
3. Link: `/intranet/reset-password?token=...`
4. Token valid for 1 hour, single-use.
5. User enters new password (min. 8 characters). Password updated, token marked used.
6. No disclosure of whether email exists (always show: *"Hvis e-mailen er registreret, er en e-mail på vej"*).

### Password Policy
- Minimum 8 characters.
- No complexity requirements.
- Stored as BCrypt hash.

### Initial User Setup
- Admin creates a new user with a name, email, instrument, role, and a temporary password.
- Admin communicates temporary password to the member out-of-band (e.g. verbally or by SMS).
- No forced first-login password change in v1 (can be added later).

### Roles
- **Admin**: Full access to all intranet pages including gig creation, member management, assistant management.
- **Member**: Can view dashboard, view all gigs (except payment field), and RSVP their own attendance. Cannot create/edit gigs or manage users.

### Route Protection
All pages under `/intranet/` require authentication. Pages under `/intranet/admin/` additionally require the `Admin` role. Unauthorized access redirects to `/intranet/login`.

---

## 6. Public Website

### Design Direction
- **Layout:** Single scrolling page (inspired by thesailors.dk).
- **Visual identity:** Modernized Tyrolean aesthetic. Clean layout with one signature accent color (forest green `#2D6A4F` primary, warm red `#C0392B` accent), strong typography, alpine-inspired but not cluttered. Similar structure to thesailors.dk but with Tyrolean personality.
- **CSS:** Bootstrap 5 + custom CSS variables for theming.
- **Mobile-first:** Fully responsive.

### Page Structure (single page, anchor-linked nav)

#### Navigation (sticky top)
- Logo (left) + nav links (right): Koncerter | Musikere | Booking | Om bandet
- Hamburger on mobile.

#### 1. Hero Section (`#hero`)
- Full-width background image. **Placeholder:** a freely licensed stock photo of a Bavarian/Tyrolean beer festival or alpine scene (e.g. from Unsplash, stored as `wwwroot/img/hero-bg.jpg`). To be replaced with an actual band photo later.
- Band name and tagline: *"Danmarks bedste tyrolerorkester"*.
- CTA button: *"Se kommende koncerter"* → scrolls to `#koncerter`.

#### 2. Upcoming Gigs Section (`#koncerter`)
- Header: *"Kommende koncerter"*
- Shows the **2 next upcoming gigs** where `Status = 'Confirmed'` and `Date >= today`.
- Each gig card shows: Date (formatted in Danish, e.g. "Lørdag 15. august 2026"), Start time, Venue name, Event type, Public description.
- Address, contact, payment, notes, internal status NOT shown.
- Below the 2-gig feature: a collapsible or scrollable list of all other confirmed future gigs (date + venue + event type only — compact format).
- If no confirmed future gigs: *"Ingen kommende koncerter. Kontakt os for booking!"*

#### 3. About Section (`#om-bandet`)
- Static text hardcoded in the Razor view. **Placeholder:** Lorem ipsum text in Danish style until the band provides real copy. The Razor view contains a clear `<!-- TODO: Replace with real band description -->` comment.
- A single band group photo. **Placeholder:** same stock photo as hero, or a second Tyrolean-themed stock photo (`wwwroot/img/band-photo.jpg`). To be replaced with a real band photo.
- Social media links: Facebook (`https://www.facebook.com/tirolerband`), Instagram (`https://instagram.com/tyrolerhat`).  
  *(These are the links from the current tyrolerhat.dk site — confirm they are still correct before launch.)*

#### 4. Musicians Section (`#musikere`)
- Dynamically rendered from active `Users` table.
- Shows each active member: **Name** + **Instrument** (if set).
- Clean card/grid layout.
- Admins are also members and appear here.

#### 5. Booking / Contact Section (`#booking`)
- Brief introductory text for bookers/promoters.
- **Contact form** fields:
  - Navn (name)
  - E-mail
  - Telefon (optional)
  - Dato / periode
  - Arrangementstype (dropdown: same EventType enum values, plus "Ved ikke")
  - Besked
  - Honeypot field (hidden, must be empty — catches bots)
- On submit: send email to configurable address (`BookingEmail` in appsettings) via SMTP.
- Success message: *"Tak for din henvendelse! Vi vender tilbage hurtigst muligt."*
- Failure: *"Der opstod en fejl. Prøv igen eller kontakt os direkte."*

#### Footer
- Copyright notice.
- Social media links.
- Discreet *"GDPR"* text link (links to a static GDPR page or PDF, matching current tyrolerhat.dk approach).
- No link to intranet login.

---

## 7. Member Intranet

### Design Direction
- Same brand identity (logo, colors) as public site.
- Utilitarian Bootstrap layout: top navbar + main content area.
- No decorative hero images or alpine backgrounds.
- Fully responsive / mobile-friendly.
- Administration dropdown opens on hover (desktop), click on mobile.

### 7.1 Login Page (`/intranet/login`)
- Email + password fields.
- *"Log ind"* button.
- *"Glemt adgangskode?"* link.
- Show lockout message if applicable.
- Redirect to `/intranet/` on success.

### 7.2 Dashboard (`/intranet/`) — All authenticated users

Split into two sections:

#### "Mangler svar" section
Shows all future non-cancelled gigs where the current member has not yet accepted or declined (RSVP status is NoResponse).

#### "Næste to arrangementer" section
Shows the **2 next upcoming gigs** (any non-cancelled status, `Date >= today`).

Each gig card shows:
- **Header:** Date, Mødetid, Load-in, Lydprøve, Spilletid (in that order), Status badge
- **Detail grid:** Møde (time + location), Load-in, Lydprøve, Spilletid, Adresse, Type
- Contact person + phone + email (Admin only)
- Payment (Admin only)
- Svarfrist (RSVP deadline)
- Public description + Internal notes
- **RSVP summary:** Accepteret / Mangler svar / Afvist counts
- **RSVP grid:** All band members' RSVP status shown in a 4-per-row grid with icons
- **Member's own RSVP buttons:** Accepteret / Afvist (only if deadline not passed)
- **Assistant list** (if any)
- **Transport section** (if any): Transport type badge, drivers (steering wheel icon), cleaner (bucket icon)

If deadline has passed: locked status shown with *"Fristen er overskredet"*.

### 7.3 Gig Calendar (`/intranet/kalender`) — All authenticated users

List of ALL future gigs (all statuses). Color-coded by status:

| Status | Color |
|---|---|
| Request | Yellow / warning |
| ContractSent | Blue / info |
| Confirmed | Green / success |
| Cancelled | Grey, strikethrough text |

Each row: **Dato, Mødetid, Load-in, Lydprøve, Spilletid, Spillested, Transport, Status**

**Transport column:** Shows transport type badge, drivers (with steering wheel icon), cleaner (with bucket icon).

Clicking a row → Gig Detail page.

**Past gigs:** Show past gigs (last 12 months) in a collapsed/greyed section at the bottom.

### 7.4 Gig Detail (`/intranet/gig/{id}`) — All authenticated users

Full gig details with same visibility rules (payment admin-only, contact info admin-only).

**Detail grid order:** Mødetidspunkt, Mødested, Load-in tidspunkt, Lydprøve tidspunkt, Spilletid, Adresse, Arrangementstype

**Transport section:** Shows transport type, drivers, and cleaner (if set).

**For Members:**
- RSVP section with their current status and buttons (if deadline not passed).
- Read-only view of all other members' RSVP status.

**For Admins (additional):**
- Edit gig button (goes to edit form).
- Status change dropdown (any → any, free transitions).
- RSVP deadline field (date picker, end of day assumed).
- *"Send påmindelser"* button: sends reminder email to all invited members with `RsvpStatus = 'NoResponse'`.
- Override RSVP dropdown: next to each member in the RSVP list, admin sees a status dropdown they can change at any time (overrides deadline lock).
- Assistant assignment section: dropdown/search to pick from existing assistants + button to go to the assistant management page.
- Delete gig button (admin only, with confirmation dialog). Can delete even with RSVPs/assistants.
- Auto-accept button: manually triggers `AutoAcceptAfterDeadlineAsync` to accept all non-declined members after deadline.

### 7.5 Create Gig (`/intranet/admin/gigs/create`) — Admin only

Form fields organized in sections:

**Tid og sted:**
- Dato (date, required)
- Mødetidspunkt (time, optional)
- Mødested (text, optional)
- Load-in tidspunkt (time, optional)
- Lydprøve tidspunkt (time, optional)
- Starttidspunkt (time, required)
- Sluttidspunkt (time, optional)
- Spillestedsnavn (venue name, required)
- Adresse (venue address, optional)
- Arrangementstype (dropdown, required)
- Status (dropdown, defaults to Request)

**Kontaktperson:**
- Navn (optional)
- Telefon (optional)
- E-mail (optional)

**Betaling (admin only):**
- Beløb i DKK (decimal, optional)

**Beskrivelse og noter:**
- Offentlig beskrivelse (textarea, optional)
- Interne noter (textarea, optional)

**Transport:**
- Transporttype (dropdown: empty, "Privat+Trailer", "Minibus+Trailer", "Sprinter")
- Kører (checkbox list of all active members, multiple selection)
- Rengøring (dropdown of all active members, only relevant for Sprinter)

On save → redirect to Gig Detail page.

### 7.6 Edit Gig (`/intranet/admin/gigs/{id}/edit`) — Admin only

Same form as Create, pre-populated. Save updates the gig.

### 7.7 Member Management (`/intranet/admin/medlemmer`) — Admin only

List of all users (active and inactive). Columns: Name, Email, Instrument, Role, Status (Active/Inactive).

Actions per user:
- **Edit** — change name, email, instrument, role.
- **Deactivate / Reactivate** — soft delete toggle.
- **Reset password** — admin sets a new temporary password directly (shown once in a modal, then hashed and saved).

**Create new user** form:
- Name, Email, Instrument (optional), Role, Temporary password.

*No self-service profile editing in v1. Members use "Glemt adgangskode" to set their own password.*

### 7.8 Assistant Management (`/intranet/admin/assistenter`) — Admin only

List of all assistants. Columns: Name, Instrument, Phone, Email.

Actions:
- Create new assistant (inline form or modal).
- Edit assistant details.
- Delete assistant (only if not assigned to any future gig — prevent orphaned data).

### 7.9 Password Reset (`/intranet/reset-password`)

Public-facing (does not require login). Accepts `?token=...` in query string.

Flow:
1. Enter new password (min 8 chars) + confirm.
2. Validate token (exists, not expired, not used).
3. Update password hash, mark token as used.
4. Redirect to login with success message.

---

## 8. Email

### SMTP Configuration (appsettings)

Email sending is abstracted behind an `IEmailService` interface. Two implementations exist:

1. **`StubEmailService`** – used in Development. Writes email content to the application log (console / debug output) instead of sending. No SMTP credentials required.
2. **`SmtpEmailService`** – used in Production. Sends via configured SMTP. Activated when `Smtp:Host` is configured in `appsettings.Production.json`.

The active implementation is registered in `Program.cs` based on `IWebHostEnvironment.IsDevelopment()`.

**`appsettings.json`** (base, committed to git — no secrets):
```json
"Smtp": {
  "Host": "",
  "Port": 587,
  "EnableSsl": true,
  "Username": "",
  "Password": "",
  "FromAddress": "noreply@tirolerbandaalburg.dk",
  "FromName": "Tirolerband Aalburg"
},
"BookingEmail": "booking@tirolerbandaalburg.dk"
```

### Email Templates (plain text + simple HTML)

#### Password Reset Email
- Subject: *"Nulstil din adgangskode – Tirolerband Aalburg Intranet"*
- Body: Link to `https://www.tirolerbandaalburg.dk/intranet/reset-password?token=...` valid for 1 hour.
- In Development: `StubEmailService` logs the reset URL to the console so the developer can click it directly.

#### RSVP Reminder Email
- Subject: *"Husk at svare på arrangement: [Venue] [Date]"*
- Body: Gig details (date, venue, event type). Link to `https://www.tirolerbandaalburg.dk/intranet/` with instruction to log in and RSVP.

#### Booking Form Internal Email
- Subject: *"Ny bookingforespørgsel fra [name]"*
- Body: All form fields.

---

## 9. Security

- **HTTPS:** Enforced via `UseHttpsRedirection()` + `UseHsts()`.
- **CSRF:** Anti-forgery tokens on all forms (default in Razor Pages).
- **SQL Injection:** Prevented by EF Core parameterized queries.
- **XSS:** Razor Pages HTML-encodes all output by default. No `@Html.Raw()` on user content.
- **Password hashing:** BCrypt with work factor 12.
- **Brute force:** 5 failed login attempts → 15-minute lockout.
- **Password reset tokens:** Cryptographically random (128-bit), single-use, 1-hour expiry.
- **Authorization:** All `/intranet/` routes require authentication. `/intranet/admin/` routes require Admin role. Razor Pages `[Authorize]` attributes + centralized policy in `Program.cs`.
- **Booking form:** Honeypot field (hidden input, rejected server-side if filled).
- **Sensitive config:** Connection string and SMTP credentials only in production appsettings file, excluded from git.
- **Payment field:** Never serialized in any public-facing API or page. Only rendered in Razor views for Admin-role users.

---

## 10. Public Site: Gig Data Visibility Rules

| Field | Public site | Intranet (Member) | Intranet (Admin) |
|---|---|---|---|
| Date + Start time | ✅ | ✅ | ✅ |
| End time | ❌ | ✅ | ✅ |
| Meeting time/location | ❌ | ✅ | ✅ |
| Load-in time | ❌ | ✅ | ✅ |
| Sound check time | ❌ | ✅ | ✅ |
| Venue name | ✅ | ✅ | ✅ |
| Venue address | ❌ | ✅ | ✅ |
| Event type | ✅ | ✅ | ✅ |
| Public description | ✅ | ✅ | ✅ |
| Internal notes | ❌ | ✅ | ✅ |
| Contact person/phone/email | ❌ | ❌ | ✅ |
| Payment (DKK) | ❌ | ❌ | ✅ |
| Status | ❌ (only Confirmed shown) | ✅ | ✅ |
| Member RSVP list | ❌ | ✅ | ✅ |
| Assistants | ❌ | ✅ | ✅ |
| Transport (type/drivers/cleaner) | ❌ | ✅ | ✅ |

---

## 11. Gig Status & Public Visibility

- **Public site:** Only shows gigs with `Status = 'Confirmed'` and `Date >= today`.
- **Cancelled** gigs: hidden from public site entirely.
- **Intranet calendar:** Shows all statuses for all future gigs. Color-coded.

---

## 12. RSVP Rules

- Members self-enroll in gigs by RSVPing. No admin assignment required.
- When a member first RSVPs to a gig, a GigMember record is auto-created with `RsvpStatus = 'NoResponse'`.
- RSVP deadline is `DateOnly` — end of day (23:59:59 UTC) is assumed.
- Members see RSVP buttons on dashboard/gig detail while `DateOnly.FromDateTime(DateTime.UtcNow) < RsvpDeadline`.
- After `RsvpDeadline`: RSVP locked for members. Admin can still update any RSVP directly.
- Two RSVP states for members: **Accepteret** | **Afvist** (plus `NoResponse` / "Mangler svar" before member acts).
- Admin sends reminder emails manually via *"Send påmindelser"* button on gig detail. Emails go to all assigned members with `RsvpStatus = 'NoResponse'`.
- After RSVP deadline passes, admin can trigger auto-accept: all members who have not actively declined are automatically set to Accepted.
- Dashboard shows all band members' RSVP status for each gig (not just those who have RSVP'd).

---

## 13. Event Types (Fixed Enum)

Stored as enum in code, displayed as Danish labels:

| Code | Danish Label |
|---|---|
| Festivaloptræden | Festivaloptræden |
| PrivatFest | Privat fest |
| Firmafest | Firmafest |
| Byfest | Byfest |
| Markedsoptræden | Markedsoptræden |
| Anden | Anden |

---

## 14. Page Map

### Public Site

| URL | Page | Auth |
|---|---|---|
| `/` | Single-page: Hero, Koncerter, Om bandet, Musikere, Booking | Public |
| `/gdpr` | Static GDPR info page | Public |

### Intranet

| URL | Page | Auth |
|---|---|---|
| `/intranet/login` | Login | Public |
| `/intranet/forgot-password` | Request password reset | Public |
| `/intranet/reset-password` | Set new password via token | Public |
| `/intranet/logout` | Logout | All members |
| `/intranet/` | Dashboard (Mangler svar + Næste to arrangementer) | All members |
| `/intranet/kalender` | Gig calendar (all future gigs) | All members |
| `/intranet/gig/{id}` | Gig detail + RSVP | All members |
| `/intranet/admin/gigs/create` | Create new gig | Admin |
| `/intranet/admin/gigs/{id}/edit` | Edit gig | Admin |
| `/intranet/admin/medlemmer` | Member management | Admin |
| `/intranet/admin/assistenter` | Assistant management | Admin |

---

## 15. Project Structure (Detailed)

```
TirolerbandAalburg.sln
│
├── TirolerbandAalburg.Data/
│   ├── Models/
│   │   ├── User.cs
│   │   ├── Gig.cs
│   │   ├── GigMember.cs
│   │   ├── GigDriver.cs
│   │   ├── Assistant.cs
│   │   ├── GigAssistant.cs
│   │   ├── PasswordResetToken.cs
│   │   ├── Message.cs              (future)
│   │   └── MeetingMinutes.cs       (future)
│   ├── Enums/
│   │   ├── GigStatus.cs
│   │   ├── EventType.cs
│   │   ├── RsvpStatus.cs
│   │   └── UserRole.cs
│   ├── AppDbContext.cs
│   ├── DbInitializer.cs
│   ├── Migrations/
│   └── TirolerbandAalburg.Data.csproj
│
└── TirolerbandAalburg.Web/
    ├── Pages/
    │   ├── Index.cshtml              (public single page)
    │   ├── Gdpr.cshtml
    │   └── Intranet/
    │       ├── Shared/
    │       │   └── _IntranetLayout.cshtml
    │       ├── Login.cshtml
    │       ├── Logout.cshtml
    │       ├── ForgotPassword.cshtml
    │       ├── ResetPassword.cshtml
    │       ├── Index.cshtml          (dashboard)
    │       ├── Kalender.cshtml
    │       ├── Gig.cshtml            (gig detail + RSVP)
    │       └── Admin/
    │           ├── Gigs/
    │           │   ├── Create.cshtml
    │           │   ├── Edit.cshtml
    │           │   └── _GigForm.cshtml
    │           ├── Medlemmer.cshtml
    │           └── Assistenter.cshtml
    ├── Services/
    │   ├── IEmailService.cs          (interface)
    │   ├── StubEmailService.cs       (Dev: logs to console)
    │   ├── SmtpEmailService.cs       (Prod: sends via SMTP)
    │   ├── AuthService.cs            (login, lockout, BCrypt)
    │   └── GigService.cs             (business logic)
    ├── Helpers/
    │   └── EnumExtensions.cs         (ToDisplayString, ToBadgeClass, ToRsvpIcon)
    ├── wwwroot/
    │   ├── css/
    │   │   ├── site.css              (public site styles)
    │   │   └── intranet.css          (intranet styles)
    │   ├── js/
    │   │   └── site.js
    │   └── img/
    │       └── band-photo.jpg        (placeholder)
    ├── appsettings.json
    ├── appsettings.Development.json  (git-ignored)
    ├── appsettings.Production.json   (git-ignored)
    ├── Program.cs
    └── TirolerbandAalburg.Web.csproj
```

---

## 16. Build & Deployment

### Publishing (Azure App Service)

Deploy via Azure App Service deployment pipeline (GitHub Actions, Azure DevOps, or Visual Studio publish).

### Database Migration

EF Core migrations run from developer machine pointing at production MySQL:
```
dotnet ef database update --project TirolerbandAalburg.Data --startup-project TirolerbandAalburg.Web
```

Or generate a SQL script for manual execution:
```
dotnet ef migrations script --project TirolerbandAalburg.Data --startup-project TirolerbandAalburg.Web
```

### Environment Configuration

Set `ASPNETCORE_ENVIRONMENT` to `Production` in Azure App Service configuration to load `appsettings.Production.json`.

---

## 17. Initial Data Seeding

The `DbInitializer.SeedAsync(AppDbContext db)` method seeds the database if the `Users` table is empty. This runs on every application start but is idempotent (checks for existence before inserting).

### Initial Members

The following 8 members are seeded. **Emails are placeholders** — replace with real email addresses before first deploy. Three of the eight are admins; the remaining five are regular members.

| Name | Instrument | Role |
|---|---|---|
| Eske | Horn | Admin |
| Martin | Konferencier og horn | Admin |
| Thomas | Sang og Cornet | Admin |
| Jonas | Cornet | Member |
| Silas | Cornet | Member |
| Mads | Euphonium | Member |
| Nikolaj | Euphonium | Member |
| Muggi | Tuba | Member |

### Seed Behaviour
- Each user is seeded with a **known temporary password** (e.g. `Tiroler2026!` — change this before production). The password is BCrypt-hashed at seed time.
- Seeding only runs if zero users exist in the database, so re-deploying will not overwrite changed passwords.
- The seed is implemented as a `DbInitializer.SeedAsync(AppDbContext db)` static method called from `Program.cs` after database initialization.

### Email Placeholder Convention
Until real email addresses are confirmed, seed emails follow the pattern: `thomas@tirolerbandaalburg.dk`, `martin@tirolerbandaalburg.dk`, etc. These must be updated to real personal emails before sending password reset links.

---

## 18. Naming Conventions

- **"Arrangement"** is used throughout the UI instead of "Optræden" or "Koncert" for intranet gig references.
- **"Medlem"** is used throughout the UI instead of "Bruger" for member references.
- **"Mangler svar"** is the display text for `RsvpStatus.NoResponse`.
- **"Svarfrist"** is the display text for RSVP deadline.
- **"Kører"** is the display text for designated drivers.
- **"Rengøring"** is the display text for bus cleaner.
- **"Lydprøve"** is the display text for sound check time.

---

## 19. Out of Scope (v1)

The following are explicitly deferred to future phases:

- Photo gallery / image management.
- Message board UI (table scaffolded only).
- Meeting minutes UI (table scaffolded only).
- Social media feed embeds.
- Past gig archive on public site.
- Email notifications to admins on member RSVP changes.
- Per-gig public visibility toggles.
- Rich text editing for gig descriptions.
- Multi-language support.
- Cookie consent banner.
- reCAPTCHA.
- Automated testing.

---

## 20. Open Questions / To Decide Before Launch

1. **Real email addresses for all 8 members.** Seed data uses placeholder `@tirolerbandaalburg.dk` addresses. Real personal emails needed so password reset links work.
2. **SMTP credentials.** Set up a `noreply@tirolerbandaalburg.dk` email account. Add credentials to `appsettings.Production.json` before deployment.
3. **Band group photo.** The hero and Om bandet sections use a placeholder stock photo. Replace `wwwroot/img/hero-bg.jpg` and `wwwroot/img/band-photo.jpg` with real band photos before launch.
4. **Om bandet text.** The about section uses Lorem ipsum placeholder text. The band needs to provide real copy.
5. **Social media links.** Confirm that `https://www.facebook.com/tirolerband` and `https://instagram.com/tyrolerhat` are the correct, current handles for the band.
6. **Temporary seed password.** The default seed password must be communicated to members out-of-band. Members should change it using "Glemt adgangskode" after first login.

---

## 21. Glossary (Danish ↔ English)

| Danish | English / Code term |
|---|---|
| Arrangement | Gig |
| Spillested | Venue |
| Mødetid | MeetingTime |
| Mødested | MeetingLocation |
| Load-in | LoadInTime |
| Lydprøve | SoundCheckTime |
| Spilletid | StartTime/EndTime |
| Tilmelding / RSVP | RSVP |
| Intranet | Intranet |
| Accepteret | Accepted (RSVP) |
| Afvist | Declined (RSVP) |
| Mangler svar | NoResponse (RSVP) |
| Svarfrist | RsvpDeadline |
| Bekræftet | Confirmed |
| Aflyst | Cancelled |
| Anmodning | Request |
| Kontrakt sendt | ContractSent |
| Assistent | Assistant (stand-in musician) |
| Kører | Driver |
| Rengøring | Bus cleaner |
| Transport | Transport type |
| Administrator | Admin (role) |
| Medlem | Member (user) |
