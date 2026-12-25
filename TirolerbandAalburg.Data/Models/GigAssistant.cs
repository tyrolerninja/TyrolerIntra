namespace TirolerbandAalburg.Data.Models;

public class GigAssistant
{
    public int GigId { get; set; }
    public int AssistantId { get; set; }

    // Navigation
    public Gig Gig { get; set; } = null!;
    public Assistant Assistant { get; set; } = null!;
}
