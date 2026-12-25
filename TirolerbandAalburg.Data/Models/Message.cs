namespace TirolerbandAalburg.Data.Models;

// Future feature: message board for band members.
// Table is scaffolded but has no UI in v1.
public class Message
{
    public int Id { get; set; }
    public int SenderId { get; set; }
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Navigation
    public User Sender { get; set; } = null!;
}
