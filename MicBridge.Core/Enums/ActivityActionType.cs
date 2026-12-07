namespace MicBridge.Core.Enums;

/// <summary>
/// Categorizes auditable studio actions stored in <see cref="Entities.ActivityLog"/>.
/// </summary>
public enum ActivityActionType
{
    Play = 0,
    Stop = 1,
    SlotAssigned = 2,
    SlotCleared = 3,
    TrackAdded = 4,
    TrackUpdated = 5,
    TrackDeleted = 6,
    PresetApplied = 7,
    AiPrompt = 8,
    System = 9
}
