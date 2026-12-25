namespace TirolerbandAalburg.Data.Models;

public class Assistant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Instrument { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation
    public ICollection<GigAssistant> GigAssistants { get; set; } = new List<GigAssistant>();
}
