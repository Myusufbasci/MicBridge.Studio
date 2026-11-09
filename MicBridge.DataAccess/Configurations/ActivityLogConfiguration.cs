using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicBridge.DataAccess.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Description).IsRequired().HasMaxLength(1000);
        builder.Property(l => l.Details).HasMaxLength(4000);
        builder.Property(l => l.ActionType).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(l => l.AudioTrack)
            .WithMany()
            .HasForeignKey(l => l.AudioTrackId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
