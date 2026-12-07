using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Business service contract for managing and triggering the 12 Stream Deck-style soundboard slots.
/// </summary>
public interface ISoundboardService
{
    Task<IReadOnlyList<SoundboardSlot>> GetAllSlotsAsync(CancellationToken cancellationToken = default);
    Task<SoundboardSlot?> GetSlotByNumberAsync(int slotNumber, CancellationToken cancellationToken = default);
    Task<SoundboardSlot> AssignTrackAsync(
        int slotNumber,
        int audioTrackId,
        bool overwrite = true,
        string? customLabel = null,
        CancellationToken cancellationToken = default);
    Task<SoundboardSlot> UpdateSlotSettingsAsync(SoundboardSlot slot, CancellationToken cancellationToken = default);
    Task<SoundboardSlot> ClearSlotAsync(int slotNumber, CancellationToken cancellationToken = default);
    Task<SoundboardSlot> TriggerSlotAsync(int slotNumber, CancellationToken cancellationToken = default);
    Task StopSlotAsync(int slotNumber, CancellationToken cancellationToken = default);
    Task StopAllAsync(CancellationToken cancellationToken = default);
}
