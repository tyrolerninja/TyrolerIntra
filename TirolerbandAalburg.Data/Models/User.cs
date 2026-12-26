using TirolerbandAalburg.Data.Enums;

namespace TirolerbandAalburg.Data.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string SessionVersion { get; set; } = Guid.NewGuid().ToString("N");
    public UserRole Role { get; set; } = UserRole.Member;
    public string? Instrument { get; set; }
    public bool IsActive { get; set; } = true;
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutEnd { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public ICollection<GigMember> GigMembers { get; set; } = new List<GigMember>();
    public ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    public ICollection<Gig> CreatedGigs { get; set; } = new List<Gig>();
    public ICollection<Message> SentMessages { get; set; } = new List<Message>();
    public ICollection<MeetingMinutes> CreatedMinutes { get; set; } = new List<MeetingMinutes>();
}
