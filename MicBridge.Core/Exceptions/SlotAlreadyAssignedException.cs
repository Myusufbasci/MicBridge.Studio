namespace MicBridge.Core.Exceptions;

/// <summary>
/// Thrown when attempting to assign a track to an occupied soundboard slot without overwrite permission.
/// </summary>
public sealed class SlotAlreadyAssignedException : MicBridgeException
{
    public int SlotNumber { get; }
    public int? ExistingAudioTrackId { get; }

    public SlotAlreadyAssignedException(int slotNumber, int? existingAudioTrackId = null)
        : base($"Soundboard slot #{slotNumber} is already assigned to another audio track.", "SLOT_ALREADY_ASSIGNED")
    {
        SlotNumber = slotNumber;
        ExistingAudioTrackId = existingAudioTrackId;
    }

    public SlotAlreadyAssignedException(int slotNumber, string message, int? existingAudioTrackId = null)
        : base(message, "SLOT_ALREADY_ASSIGNED")
    {
        SlotNumber = slotNumber;
        ExistingAudioTrackId = existingAudioTrackId;
    }
}
