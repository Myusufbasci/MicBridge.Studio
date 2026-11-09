using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MicBridge.DataAccess.Configurations;

public class SoundboardSlotConfiguration : IEntityTypeConfiguration<SoundboardSlot>
{
    public void Configure(EntityTypeBuilder<SoundboardSlot> builder)
    {
        builder.ToTable("SoundboardSlots");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.SlotNumber).IsUnique();
        builder.Property(s => s.HotkeyChord).HasMaxLength(30);

        // Field access keeps EF from calling the validating setters while materialising rows.
        builder.Property(s => s.Volume).HasField("_volume").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Property(s => s.SlotNumber).HasField("_slotNumber").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(s => s.IsAssigned);

        // Deleting a sound empties the slots that used it.
        builder.HasOne(s => s.AudioTrack)
            .WithMany(t => t.SoundboardSlots)
            .HasForeignKey(s => s.AudioTrackId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
