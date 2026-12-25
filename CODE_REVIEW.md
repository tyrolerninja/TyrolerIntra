# Code review findings

Reviewed 2026-12-23. Scope: hand-written C# services, Razor Page handlers/views, and EF relationships in `TirolerbandAalburg.Web` and `TirolerbandAalburg.Data`; generated migrations and dependencies were used only to confirm behavior. Severity describes the impact on correctness or maintainability; confidence describes how strongly the cited code supports the finding. No application source was edited.

| ID | Severity | Confidence | Finding |
| --- | --- | --- | --- |
| 1 | Medium | High | Combined gig/driver edits can send duplicate notifications |
| 2 | High | High | Seeded users share a hard-coded initial password |
| 3 | High | High | Assistant deletion can fail for past assignments |
| 4 | Medium | High | Admin member forms validate unrelated inputs and edit skips validation |
| 5 | Medium | High | Auto-accept counts and rewrites already accepted RSVPs |
| 6 | Medium | High | Copying a gig reports an empty source venue name |
| 7 | Medium | High | RSVPs and reminders disagree about who is pending |
| 8 | Medium | High | Gig creation/editing is split across independently saved operations |
| 9 | Medium | High | Authorization cookies retain roles and access after account changes |
| 10 | Medium | High | Gig detail and dashboard use different RSVP counting rules |
| 11 | Low | High | Change-notification email bodies are duplicated |
| 12 | Low | High | Assistant handlers bypass their form models and parse IDs unsafely |

## Findings

### 1. Combined gig/driver edits can send duplicate notifications

**Severity: Medium · Confidence: High.** `EditModel.OnPostAsync` calls `UpdateGigAsync` and then `UpdateGigDriversAsync` (`TirolerbandAalburg.Web/Pages/Intranet/Admin/Gigs/Edit.cshtml.cs:63-87`). Each operation saves and independently notifies attendees if its fields changed (`TirolerbandAalburg.Web/Services/GigService.cs:115-125,271-295`). An edit to both venue and drivers sends two emails: the first before the driver change, the second afterward. Consolidate the edit and send one notification after the complete update.

### 2. Seeded users share a hard-coded initial password

**Severity: High · Confidence: High.** `TirolerbandAalburg.Data/DbInitializer.cs:9-20,24-113` hashes one constant once and assigns the hash to every seeded account, including administrators. `TirolerbandAalburg.Web/Program.cs:83-88` runs this seeding at application startup when no users exist. A fresh deployment consequently starts with multiple accounts protected by the same predictable source-controlled credential. Use per-account, securely provisioned initial credentials or invitation/reset flows, and require rotation as part of onboarding. The report deliberately does not reproduce the credential.

### 3. Assistant deletion can fail for past assignments

**Severity: High · Confidence: High.** `TirolerbandAalburg.Web/Pages/Intranet/Admin/Assistenter.cshtml.cs:109-130` blocks deletion only when the assistant has a future gig, then removes the assistant without removing historical `GigAssistant` rows. `TirolerbandAalburg.Data/AppDbContext.cs:66-70` configures that foreign key with `DeleteBehavior.Restrict`. An assistant assigned only to past gigs passes the check but `SaveChangesAsync` is rejected by the database, yielding an error page instead of the promised deletion. Decide whether historical assignments should be retained (disallow deletion or archive the assistant) or deleted explicitly.

### 4. Admin member forms validate unrelated inputs and edit skips validation

**Severity: Medium · Confidence: High.** Both `[BindProperty]` models (`CreateInput` and `EditInput`) have required name/email fields, and `CreateInput` also requires a password (`TirolerbandAalburg.Web/Pages/Intranet/Admin/Medlemmer.cshtml.cs:25-29,125-164`). The create and edit forms submit only their own input prefix (`.../Admin/Medlemmer.cshtml:96-131,144-173`). `OnPostCreateAsync` checks the *whole* `ModelState` (`Medlemmer.cshtml.cs:38-44`), so a valid create submission can fail because `EditInput` is empty. `OnPostEditAsync` instead ignores `ModelState` (`:72-89`) and can save an empty or invalid email/name. Validate only the model for the selected handler, and apply the same validation to editing.

### 5. Auto-accept counts and rewrites already accepted RSVPs

**Severity: Medium · Confidence: High.** `TirolerbandAalburg.Web/Services/GigService.cs:312-339` chooses all records whose status is not `Declined`, including those already `Accepted`. Re-running auto-accept updates their timestamps and reports them as newly accepted every time; the gig page displays that count as newly auto-accepted (`TirolerbandAalburg.Web/Pages/Intranet/Gig.cshtml.cs:149-157`). Restrict the operation to `NoResponse` rows so it is idempotent and preserves acceptance history.

### 6. Copying a gig reports an empty source venue name

**Severity: Medium · Confidence: High.** `SourceVenueName` is assigned in `CopyModel.OnGetAsync` but not in `OnPostAsync` (`TirolerbandAalburg.Web/Pages/Intranet/Admin/Gigs/Copy.cshtml.cs:20-28,59-105`). A POST creates a new page-model instance, so the success message interpolates the property's empty default, even though `sourceGig` has been loaded. Use `sourceGig.VenueName` for the message. On invalid POST, populate the source name and ID before returning `Page()` so the breadcrumb and context also remain correct.

### 7. RSVPs and reminders disagree about who is pending

**Severity: Medium · Confidence: High.** New gigs do not create `GigMember` rows (`TirolerbandAalburg.Web/Services/GigService.cs:104-112`; `.../Admin/Gigs/Create.cshtml.cs:35-62`). Members receive a row only after self-RSVP (`GigService.cs:143-177`). The dashboard treats a missing row as a pending response (`.../Pages/Intranet/Index.cshtml.cs:31-34`), but `SendRsvpRemindersAsync` only emails existing rows with `NoResponse` (`GigService.cs:219-237`). Thus a new gig can show everyone as pending while the reminder handler reports that everyone has answered. Materialize invitation rows on creation or derive reminder recipients from the eligible member set.

### 8. Gig creation/editing is split across independently saved operations

**Severity: Medium · Confidence: High.** Creation saves a gig first, then drivers; copy saves the gig, drivers, and assistants separately (`.../Admin/Gigs/Create.cshtml.cs:59-60`, `Copy.cshtml.cs:97-102`). Edit saves the gig and sends notifications before saving drivers (`Edit.cshtml.cs:86-87`; `GigService.cs:115-125,271-295`). A failed later operation leaves a partly created/updated gig; editing both details and drivers can email the old driver list and then send a second message. Make the database changes atomic and notify once after successful completion.

### 9. Authorization cookies retain roles and access after account changes

**Severity: Medium · Confidence: High.** Sign-in snapshots the user's role into cookie claims (`TirolerbandAalburg.Web/Services/AuthService.cs:90-109`); authorization uses that claim (`TirolerbandAalburg.Web/Program.cs:16-34,54-64`). Admin actions can change role, active status, or password (`.../Pages/Intranet/Admin/Medlemmer.cshtml.cs:72-120`), but no cookie validation reloads the user on subsequent requests. An already signed-in account can therefore retain a former admin role or continue using an active session after deactivation/password reset, until cookie expiry (configured for 12 hours). Revalidate identity/role/activity at an appropriate interval or revoke existing sessions on account changes.

### 10. Gig detail and dashboard use different RSVP counting rules

**Severity: Medium · Confidence: High.** The detail page counts only existing `GigMember` rows (`TirolerbandAalburg.Web/Pages/Intranet/Gig.cshtml:8-12,139-152`), while the dashboard calculates pending as all active members minus accepted and declined (`.../Pages/Intranet/Index.cshtml:90-95,324-328`). On a newly created gig, detail says nobody has signed up, while dashboard counts every active member as pending. Derive both displays from one explicit set of invited/eligible users and the same RSVP aggregation.

### 11. Change-notification email bodies are duplicated

**Severity: Low · Confidence: High.** `BuildGigNotificationBody` and `BuildGigChangeBody` in `TirolerbandAalburg.Web/Services/GigService.cs:374-412,464-502` duplicate almost every field and line of formatting. A new gig detail must be added in both places or recipients receive inconsistent information. Keep the different introductory sentence but share one body/detail formatter.

### 12. Assistant handlers bypass their form models and parse IDs unsafely

**Severity: Low · Confidence: High.** Despite defined, annotated `AssistantFormModel` bindings (`TirolerbandAalburg.Web/Pages/Intranet/Admin/Assistenter.cshtml.cs:17-21,136-153`), both handlers read raw `Request.Form` keys and duplicate manual validation (`:29-52,69-97`). `OnPostEditAsync` calls `int.Parse` on a form value (`:71`), so a missing or malformed ID throws instead of producing a validation response; the build reports CS8604 at this line. Bind and validate the selected form model and handle invalid IDs explicitly.

## Verification

`dotnet build TirolerbandAalburg.sln --no-restore -p:OutputPath="C:\Users\ceh\AppData\Local\Temp\opencode\review-build\"` succeeded with one warning (CS8604 in `Assistenter.cshtml.cs:71`). Default-output builds could not copy web binaries because a running web process and Visual Studio held them open. No test project was found; findings are based on static code-path review rather than runtime/database integration tests.
