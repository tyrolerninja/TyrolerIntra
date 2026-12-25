using TirolerbandAalburg.Data.Enums;

namespace TirolerbandAalburg.Data.Models;

public class GigMember
{
    public int GigId { get; set; }
    public int UserId { get; set; }
    public RsvpStatus RsvpStatus { get; set; } = RsvpStatus.NoResponse;
    public DateTime? RsvpUpdatedAt { get; set; }

    // Navigation
    public Gig Gig { get; set; } = null!;
    public User User { get; set; } = null!;
}
