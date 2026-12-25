using System.Globalization;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data;
using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;
using TirolerbandAalburg.Web.Helpers;

namespace TirolerbandAalburg.Web.Services;

public class GigService
{
    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly IConfiguration _config;

    public GigService(AppDbContext db, IEmailService email, IConfiguration config)
    {
        _db = db;
        _email = email;
        _config = config;
    }

    /// <summary>Returns the next N upcoming confirmed gigs for the public site.</summary>
    public async Task<List<Gig>> GetPublicUpcomingGigsAsync(int count = 2)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await _db.Gigs
            .Where(g => g.Status == GigStatus.Confirmed && g.Date >= today)
            .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>Returns all remaining confirmed future gigs beyond the featured ones.</summary>
    public async Task<List<Gig>> GetPublicRemainingGigsAsync(int skip = 2)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await _db.Gigs
            .Where(g => g.Status == GigStatus.Confirmed && g.Date >= today)
            .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
            .Skip(skip)
            .ToListAsync();
    }

    /// <summary>Returns the next 2 non-cancelled gigs for the intranet dashboard.</summary>
    public async Task<List<Gig>> GetIntranetDashboardGigsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await _db.Gigs
            .Include(g => g.GigMembers).ThenInclude(gm => gm.User)
            .Include(g => g.GigAssistants).ThenInclude(ga => ga.Assistant)
            .Where(g => g.Status != GigStatus.Cancelled && g.Date >= today)
            .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
            .Take(2)
            .ToListAsync();
    }

    /// <summary>Returns all future non-cancelled gigs for the intranet dashboard.</summary>
    public async Task<List<Gig>> GetIntranetAllFutureGigsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await _db.Gigs
            .Include(g => g.GigMembers).ThenInclude(gm => gm.User)
            .Include(g => g.GigAssistants).ThenInclude(ga => ga.Assistant)
            .Include(g => g.GigDrivers).ThenInclude(gd => gd.User)
            .Include(g => g.Cleaner)
            .Where(g => g.Status != GigStatus.Cancelled && g.Date >= today)
            .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
            .ToListAsync();
    }

    /// <summary>Returns all active band members.</summary>
    public async Task<List<User>> GetAllActiveMembersAsync()
    {
        return await _db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .ToListAsync();
    }

    /// <summary>Returns all gigs for the intranet calendar (future + recent past 12 months).</summary>
    public async Task<List<Gig>> GetIntranetCalendarGigsAsync()
    {
        var cutoff = DateOnly.FromDateTime(DateTime.Today.AddMonths(-12));
        return await _db.Gigs
            .Include(g => g.GigDrivers).ThenInclude(gd => gd.User)
            .Include(g => g.Cleaner)
            .Where(g => g.Date >= cutoff)
            .OrderBy(g => g.Date).ThenBy(g => g.StartTime)
            .ToListAsync();
    }

    /// <summary>Returns a single gig with all related data.</summary>
    public async Task<Gig?> GetGigDetailAsync(int id)
    {
        return await _db.Gigs
            .Include(g => g.GigMembers).ThenInclude(gm => gm.User)
            .Include(g => g.GigAssistants).ThenInclude(ga => ga.Assistant)
            .Include(g => g.GigDrivers).ThenInclude(gd => gd.User)
            .Include(g => g.Cleaner)
            .Include(g => g.CreatedBy)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    /// <summary>Creates a gig and its assignments in one save.</summary>
    public async Task<Gig> CreateGigAsync(Gig gig, IEnumerable<int> driverIds, IEnumerable<int>? assistantIds = null)
    {
        gig.CreatedAt = DateTime.UtcNow;
        gig.UpdatedAt = DateTime.UtcNow;
        foreach (var userId in driverIds.Distinct())
            gig.GigDrivers.Add(new GigDriver { UserId = userId });
        if (assistantIds != null)
        {
            foreach (var assistantId in assistantIds.Distinct())
                gig.GigAssistants.Add(new GigAssistant { AssistantId = assistantId });
        }
        _db.Gigs.Add(gig);
        await _db.SaveChangesAsync();
        return gig;
    }

    /// <summary>Updates a gig and its drivers together, then notifies attendees about relevant changes.</summary>
    public async Task UpdateGigAsync(Gig gig, IEnumerable<int> driverIds, bool sendNotification = true)
    {
        // The edit page has already changed this tracked entity. Read the saved
        // values directly so change detection does not reuse its pending changes.
        var entry = _db.Entry(gig);
        var original = await entry.GetDatabaseValuesAsync()
            ?? throw new InvalidOperationException($"Gig {gig.Id} not found.");
        var changes = GetNotifiableChanges(original, gig);

        await _db.Entry(gig).Collection(g => g.GigDrivers).LoadAsync();
        var existing = gig.GigDrivers.ToList();
        var requestedIds = driverIds.ToHashSet();

        _db.GigDrivers.RemoveRange(existing.Where(gd => !requestedIds.Contains(gd.UserId)));
        foreach (var userId in requestedIds.Except(existing.Select(gd => gd.UserId)))
            gig.GigDrivers.Add(new GigDriver { UserId = userId });

        gig.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        if (sendNotification && changes.Count > 0)
            await NotifyGigChangedAsync(gig.Id, changes);
    }

    /// <summary>
    /// Updates the RSVP deadline for a gig.
    /// </summary>
    public async Task UpdateGigRsvpDeadlineAsync(int gigId, DateOnly? deadline)
    {
        var gig = await _db.Gigs.FindAsync(gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        gig.RsvpDeadline = deadline;
        gig.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

    }

    /// <summary>Updates a member's own RSVP (blocked after deadline). Auto-creates GigMember if not exists.</summary>
    public async Task<bool> UpdateMemberRsvpAsync(int gigId, int userId, RsvpStatus status)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigMembers)
            .FirstOrDefaultAsync(g => g.Id == gigId);

        if (gig == null) return false;

        // Enforce deadline for self-RSVP
        if (gig.RsvpDeadline.HasValue)
        {
            var deadlineEndOfDay = gig.RsvpDeadline.Value.ToDateTime(new TimeOnly(23, 59, 59)).ToUniversalTime();
            if (DateTime.UtcNow > deadlineEndOfDay)
                return false;
        }

        // Auto-create GigMember record if member hasn't RSVP'd yet
        var member = gig.GigMembers.FirstOrDefault(gm => gm.UserId == userId);
        if (member == null)
        {
            member = new GigMember
            {
                GigId = gigId,
                UserId = userId,
                RsvpStatus = RsvpStatus.NoResponse,
                RsvpUpdatedAt = null
            };
            gig.GigMembers.Add(member);
        }

        member.RsvpStatus = status;
        member.RsvpUpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Admin override — sets RSVP regardless of deadline.</summary>
    public async Task AdminSetRsvpAsync(int gigId, int userId, RsvpStatus status)
    {
        var member = await _db.GigMembers
            .FirstOrDefaultAsync(gm => gm.GigId == gigId && gm.UserId == userId)
            ?? throw new InvalidOperationException($"GigMember {gigId}/{userId} not found.");

        member.RsvpStatus = status;
        member.RsvpUpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    /// <summary>Updates the list of assistants on a gig.</summary>
    public async Task UpdateGigAssistantsAsync(int gigId, List<int> assistantIds)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigAssistants)
            .FirstOrDefaultAsync(g => g.Id == gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        var existing = gig.GigAssistants.ToList();
        var existingIds = existing.Select(ga => ga.AssistantId).ToHashSet();

        var toRemove = existing.Where(ga => !assistantIds.Contains(ga.AssistantId)).ToList();
        _db.GigAssistants.RemoveRange(toRemove);

        var toAdd = assistantIds.Where(id => !existingIds.Contains(id)).ToList();
        foreach (var aid in toAdd)
        {
            _db.GigAssistants.Add(new GigAssistant { GigId = gigId, AssistantId = aid });
        }

        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Sends RSVP reminder emails to all invited members with NoResponse status.
    /// Returns the count of emails sent.
    /// </summary>
    public async Task<int> SendRsvpRemindersAsync(int gigId)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigMembers).ThenInclude(gm => gm.User)
            .FirstOrDefaultAsync(g => g.Id == gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        var noResponse = gig.GigMembers
            .Where(gm => gm.RsvpStatus == RsvpStatus.NoResponse)
            .ToList();

        foreach (var gm in noResponse)
        {
            await _email.SendRsvpReminderAsync(
                gm.User.Email, gm.User.Name,
                gig.VenueName, gig.Date);
        }

        return noResponse.Count;
    }

    /// <summary>Deletes a gig and all related data.</summary>
    public async Task<bool> DeleteGigAsync(int gigId)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigMembers)
            .Include(g => g.GigAssistants)
            .FirstOrDefaultAsync(g => g.Id == gigId);

        if (gig == null) return false;

        _db.GigMembers.RemoveRange(gig.GigMembers);
        _db.GigAssistants.RemoveRange(gig.GigAssistants);
        _db.Gigs.Remove(gig);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>Updates gig status. Notifies attendees if changed.</summary>
    public async Task UpdateGigStatusAsync(int gigId, GigStatus status, bool sendNotification = true)
    {
        var gig = await _db.Gigs.FindAsync(gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        var previousStatus = gig.Status;
        gig.Status = status;
        gig.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        if (sendNotification && previousStatus != status)
            await NotifyGigChangedAsync(gigId, new[] { FormatChange("Status", previousStatus.ToDisplayString(), status.ToDisplayString()) });
    }

    /// <summary>Updates gig drivers.</summary>
    public async Task UpdateGigDriversAsync(int gigId, List<int> driverIds)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigDrivers)
            .FirstOrDefaultAsync(g => g.Id == gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        var existing = gig.GigDrivers.ToList();
        var existingIds = existing.Select(gd => gd.UserId).ToHashSet();

        var toRemove = existing.Where(gd => !driverIds.Contains(gd.UserId)).ToList();
        _db.GigDrivers.RemoveRange(toRemove);

        var toAdd = driverIds.Where(id => !existingIds.Contains(id)).ToList();
        foreach (var uid in toAdd)
        {
            _db.GigDrivers.Add(new GigDriver { GigId = gigId, UserId = uid });
        }

        await _db.SaveChangesAsync();

    }

    /// <summary>Updates gig transport and cleaner.</summary>
    public async Task UpdateGigTransportAsync(int gigId, string? transport, int? cleanerId)
    {
        var gig = await _db.Gigs.FindAsync(gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        gig.Transport = transport;
        gig.CleanerId = cleanerId;
        gig.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

    }

    /// <summary>Auto-accepts members with no response after the RSVP deadline passes.</summary>
    public async Task<int> AutoAcceptAfterDeadlineAsync(int gigId)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigMembers)
            .FirstOrDefaultAsync(g => g.Id == gigId)
            ?? throw new InvalidOperationException($"Gig {gigId} not found.");

        if (!gig.RsvpDeadline.HasValue)
            throw new InvalidOperationException("Gig has no RSVP deadline set.");

        var deadlineEndOfDay = gig.RsvpDeadline.Value.ToDateTime(new TimeOnly(23, 59, 59)).ToUniversalTime();
        if (DateTime.UtcNow <= deadlineEndOfDay)
            return 0;

        var toAccept = gig.GigMembers
            .Where(gm => gm.RsvpStatus == RsvpStatus.NoResponse)
            .ToList();

        foreach (var gm in toAccept)
        {
            gm.RsvpStatus = RsvpStatus.Accepted;
            gm.RsvpUpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return toAccept.Count;
    }

    private static string BuildGigBody(Gig gig, CultureInfo da, IReadOnlyCollection<string> changes, string gigUrl)
    {
        var dateStr = gig.Date.ToString("dddd 'd.' d. MMMM yyyy", da);
        var lines = new List<string>
        {
            "Hej,",
            "",
            "Følgende oplysninger om arrangementet er ændret:",
            ""
        };

        lines.AddRange(changes);
        lines.Add("");
        lines.Add("Aktuelle arrangementsdetaljer:");
        lines.Add($"Arrangement: {gig.VenueName}");
        lines.Add($"Dato: {dateStr}");
        lines.Add($"Status: {gig.Status.ToDisplayString()}");
        lines.Add($"Mødetidspunkt: {FormatTime(gig.MeetingTime)}");
        lines.Add($"Mødested: {FormatLocation(gig.MeetingLocation)}");
        lines.Add($"Load-in: {FormatTime(gig.LoadInTime)}");
        lines.Add($"Lydprøve: {FormatTime(gig.SoundCheckTime)}");
        lines.Add($"Spilletid: {FormatTime(gig.StartTime)} – {FormatTime(gig.EndTime)}");
        lines.Add($"Adresse: {FormatLocation(gig.VenueAddress)}");

        lines.Add("");
        lines.Add("Se arrangementet på intranettet for yderligere detaljer:");
        lines.Add(gigUrl);
        lines.Add("");
        lines.Add("Med venlig hilsen");
        lines.Add("Tirolerband Aalburg");

        return string.Join("\n", lines);
    }

    private static List<string> GetNotifiableChanges(PropertyValues old, Gig @new)
    {
        var changes = new List<string>();
        if (old.GetValue<GigStatus>(nameof(Gig.Status)) != @new.Status)
            changes.Add(FormatChange("Status", old.GetValue<GigStatus>(nameof(Gig.Status)).ToDisplayString(), @new.Status.ToDisplayString()));
        if (old.GetValue<TimeOnly?>(nameof(Gig.MeetingTime)) != @new.MeetingTime)
            changes.Add(FormatChange("Mødetidspunkt", FormatTime(old.GetValue<TimeOnly?>(nameof(Gig.MeetingTime))), FormatTime(@new.MeetingTime)));
        if (old.GetValue<string?>(nameof(Gig.MeetingLocation)) != @new.MeetingLocation)
            changes.Add(FormatChange("Mødested", FormatLocation(old.GetValue<string?>(nameof(Gig.MeetingLocation))), FormatLocation(@new.MeetingLocation)));
        if (old.GetValue<TimeOnly>(nameof(Gig.StartTime)) != @new.StartTime)
            changes.Add(FormatChange("Spillets starttid", FormatTime(old.GetValue<TimeOnly>(nameof(Gig.StartTime))), FormatTime(@new.StartTime)));
        if (old.GetValue<TimeOnly?>(nameof(Gig.EndTime)) != @new.EndTime)
            changes.Add(FormatChange("Spillets sluttid", FormatTime(old.GetValue<TimeOnly?>(nameof(Gig.EndTime))), FormatTime(@new.EndTime)));
        return changes;
    }

    private static string FormatTime(TimeOnly? time) => time.HasValue ? $"kl. {time.Value:HH:mm}" : "Ikke angivet";

    private static string FormatLocation(string? location) => string.IsNullOrWhiteSpace(location) ? "Ikke angivet" : location;

    private static string FormatChange(string label, string previous, string current) => $"{label}: {previous} → {current}";

    private async Task NotifyGigChangedAsync(int gigId, IReadOnlyCollection<string> changes)
    {
        var gig = await _db.Gigs
            .Include(g => g.GigMembers).ThenInclude(gm => gm.User)
            .Include(g => g.GigAssistants).ThenInclude(ga => ga.Assistant)
            .FirstOrDefaultAsync(g => g.Id == gigId);

        if (gig == null) return;

        var da = new CultureInfo("da-DK");
        var dateStr = gig.Date.ToString("dddd 'd.' d. MMMM yyyy", da);
        var subject = $"Ændring: {gig.VenueName} – {dateStr}";
        var baseUrl = _config["AppBaseUrl"] ?? "https://www.tirolerbandaalburg.dk";
        var body = BuildGigBody(gig, da, changes, $"{baseUrl.TrimEnd('/')}/intranet/gig/{gig.Id}");

        var messages = new List<EmailMessage>();

        foreach (var gm in gig.GigMembers.Where(gm => gm.RsvpStatus == RsvpStatus.Accepted))
        {
            messages.Add(new EmailMessage(gm.User.Email, gm.User.Name, subject, body));
        }

        foreach (var ga in gig.GigAssistants.Where(ga => !string.IsNullOrWhiteSpace(ga.Assistant.Email)))
        {
            messages.Add(new EmailMessage(ga.Assistant.Email!, ga.Assistant.Name, subject, body));
        }

        if (messages.Count > 0)
            await _email.SendManyAsync(messages);
    }
}
