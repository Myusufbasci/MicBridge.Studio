using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Data;

/// <summary>
/// Entity Framework Core SQLite database context for MicBridge Studio.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AudioTrack> AudioTracks => Set<AudioTrack>();
    public DbSet<SoundboardSlot> SoundboardSlots => Set<SoundboardSlot>();
    public DbSet<VoicePreset> VoicePresets => Set<VoicePreset>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name).IsRequired().HasMaxLength(80);
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.Property(c => c.IconKey).IsRequired().HasMaxLength(50);
            entity.Property(c => c.ColorHex).IsRequired().HasMaxLength(7);

            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<AudioTrack>(entity =>
        {
            entity.ToTable("AudioTracks");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Title).IsRequired().HasMaxLength(150);
            entity.Property(t => t.FilePath).IsRequired().HasMaxLength(500);
            entity.Property(t => t.Format).IsRequired().HasMaxLength(16);
            entity.Property(t => t.Tags).HasMaxLength(400);

            entity.HasOne(t => t.Category)
                .WithMany(c => c.AudioTracks)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SoundboardSlot>(entity =>
        {
            entity.ToTable("SoundboardSlots");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.CustomLabel).HasMaxLength(60);
            entity.Property(s => s.HotkeyChord).IsRequired().HasMaxLength(32);
            entity.Property(s => s.AccentColorHex).HasMaxLength(7);

            entity.Ignore(s => s.MobileFavoriteShape);
            entity.Ignore(s => s.IsAssigned);
            entity.Ignore(s => s.DisplayLabel);

            entity.HasIndex(s => s.SlotNumber).IsUnique();

            entity.HasOne(s => s.AudioTrack)
                .WithMany(t => t.SoundboardSlots)
                .HasForeignKey(s => s.AudioTrackId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<VoicePreset>(entity =>
        {
            entity.ToTable("VoicePresets");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PresetName).IsRequired().HasMaxLength(80);
            entity.Property(p => p.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.ToTable("ActivityLogs");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Description).IsRequired().HasMaxLength(300);
            entity.Property(l => l.Details).HasMaxLength(2000);

            entity.HasIndex(l => l.Timestamp);
        });
    }
}
