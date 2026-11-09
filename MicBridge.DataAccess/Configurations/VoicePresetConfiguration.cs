using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicBridge.DataAccess.Configurations;

public class VoicePresetConfiguration : IEntityTypeConfiguration<VoicePreset>
{
    public void Configure(EntityTypeBuilder<VoicePreset> builder)
    {
        builder.ToTable("VoicePresets");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.PresetName).IsRequired().HasMaxLength(50);
        builder.Property(p => p.Description).HasMaxLength(500);
    }
}
