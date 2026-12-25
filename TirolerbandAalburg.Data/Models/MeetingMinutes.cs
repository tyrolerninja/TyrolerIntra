namespace TirolerbandAalburg.Data.Models;

// Future feature: meeting minutes for the band.
// Table is scaffolded but has no UI in v1.
public class MeetingMinutes
{
    public int Id { get; set; }
    public DateOnly MeetingDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public User CreatedBy { get; set; } = null!;
}
