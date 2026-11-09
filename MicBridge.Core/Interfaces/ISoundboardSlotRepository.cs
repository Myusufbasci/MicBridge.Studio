namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// Soundboard slotlarına özel sorguları içeren depo arayüzü.
/// </summary>
public interface ISoundboardSlotRepository : IRepository<SoundboardSlot>
{
    Task<List<SoundboardSlot>> GetAllWithTracksAsync();
    Task<SoundboardSlot?> GetBySlotNumberAsync(int slotNumber);
}
