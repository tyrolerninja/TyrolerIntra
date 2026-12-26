using Microsoft.EntityFrameworkCore;
using TirolerbandAalburg.Data.Models;

namespace TirolerbandAalburg.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Gig> Gigs => Set<Gig>();
    public DbSet<GigMember> GigMembers => Set<GigMember>();
    public DbSet<Assistant> Assistants => Set<Assistant>();
    public DbSet<GigAssistant> GigAssistants => Set<GigAssistant>();
    public DbSet<GigDriver> GigDrivers => Set<GigDriver>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MeetingMinutes> MeetingMinutes => Set<MeetingMinutes>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // GigMember composite PK
        modelBuilder.Entity<GigMember>()
            .HasKey(gm => new { gm.GigId, gm.UserId });

        modelBuilder.Entity<GigMember>()
            .HasOne(gm => gm.Gig)
            .WithMany(g => g.GigMembers)
            .HasForeignKey(gm => gm.GigId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GigMember>()
            .HasOne(gm => gm.User)
            .WithMany(u => u.GigMembers)
            .HasForeignKey(gm => gm.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // GigDriver composite PK
        modelBuilder.Entity<GigDriver>()
            .HasKey(gd => new { gd.GigId, gd.UserId });

        modelBuilder.Entity<GigDriver>()
            .HasOne(gd => gd.Gig)
            .WithMany(g => g.GigDrivers)
            .HasForeignKey(gd => gd.GigId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GigDriver>()
            .HasOne(gd => gd.User)
            .WithMany()
            .HasForeignKey(gd => gd.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // GigAssistant composite PK
        modelBuilder.Entity<GigAssistant>()
            .HasKey(ga => new { ga.GigId, ga.AssistantId });

        modelBuilder.Entity<GigAssistant>()
            .HasOne(ga => ga.Gig)
            .WithMany(g => g.GigAssistants)
            .HasForeignKey(ga => ga.GigId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GigAssistant>()
            .HasOne(ga => ga.Assistant)
            .WithMany(a => a.GigAssistants)
            .HasForeignKey(ga => ga.AssistantId)
            .OnDelete(DeleteBehavior.Restrict);

        // User email unique index
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(u => u.SessionVersion)
            .HasMaxLength(32);

        // PasswordResetToken unique index on Token
        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(t => t.Token)
            .IsUnique();

        // Gig → CreatedBy (restrict delete to preserve history)
        modelBuilder.Entity<Gig>()
            .HasOne(g => g.CreatedBy)
            .WithMany(u => u.CreatedGigs)
            .HasForeignKey(g => g.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Message → Sender
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany(u => u.SentMessages)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        // MeetingMinutes → CreatedBy
        modelBuilder.Entity<MeetingMinutes>()
            .HasOne(mm => mm.CreatedBy)
            .WithMany(u => u.CreatedMinutes)
            .HasForeignKey(mm => mm.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Decimal precision for payment
        modelBuilder.Entity<Gig>()
            .Property(g => g.PaymentDKK)
            .HasPrecision(10, 2);
    }
}
