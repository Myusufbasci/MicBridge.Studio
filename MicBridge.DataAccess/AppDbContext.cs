using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess;

/// <summary>
/// Uygulamanın SQLite veritabanı oturumu (Code-First).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AudioTrack> AudioTracks => Set<AudioTrack>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<SoundboardSlot> SoundboardSlots => Set<SoundboardSlot>();
    public DbSet<VoicePreset> VoicePresets => Set<VoicePreset>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
