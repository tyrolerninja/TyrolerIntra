namespace TirolerbandAalburg.Data.Models;

public class GigDriver
{
    public int GigId { get; set; }
    public int UserId { get; set; }

    // Navigation
    public Gig Gig { get; set; } = null!;
    public User User { get; set; } = null!;
}
