using TirolerbandAalburg.Data.Enums;

namespace TirolerbandAalburg.Data.Models;

public class Gig
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public TimeOnly? LoadInTime { get; set; }
    public TimeOnly? SoundCheckTime { get; set; }
    public TimeOnly? MeetingTime { get; set; }
    public string? MeetingLocation { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string? VenueAddress { get; set; }
    public EventType EventType { get; set; }
    public string? ContactPerson { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public decimal? PaymentDKK { get; set; }
    public string? PublicDescription { get; set; }
    public string? InternalNotes { get; set; }
    public GigStatus Status { get; set; } = GigStatus.Request;
    public DateOnly? RsvpDeadline { get; set; }
    public string? Transport { get; set; }
    public int? CleanerId { get; set; }
    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public User CreatedBy { get; set; } = null!;
    public User? Cleaner { get; set; }
    public ICollection<GigMember> GigMembers { get; set; } = new List<GigMember>();
    public ICollection<GigAssistant> GigAssistants { get; set; } = new List<GigAssistant>();
    public ICollection<GigDriver> GigDrivers { get; set; } = new List<GigDriver>();
}
