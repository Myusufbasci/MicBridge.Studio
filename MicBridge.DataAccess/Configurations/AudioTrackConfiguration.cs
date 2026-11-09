using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicBridge.DataAccess.Configurations;

public class AudioTrackConfiguration : IEntityTypeConfiguration<AudioTrack>
{
    public void Configure(EntityTypeBuilder<AudioTrack> builder)
    {
        builder.ToTable("AudioTracks");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).IsRequired().HasMaxLength(100);
        builder.Property(t => t.FilePath).IsRequired().HasMaxLength(500);
        builder.Property(t => t.Format).HasConversion<string>().HasMaxLength(10);

        builder.HasMany(t => t.Tags)
            .WithMany(g => g.AudioTracks)
            .UsingEntity<Dictionary<string, object>>(
                "AudioTrackTags",
                j => j.HasOne<Tag>().WithMany().HasForeignKey("TagId").OnDelete(DeleteBehavior.Cascade),
                j => j.HasOne<AudioTrack>().WithMany().HasForeignKey("AudioTrackId").OnDelete(DeleteBehavior.Cascade),
                j => j.HasKey("AudioTrackId", "TagId"));
    }
}
