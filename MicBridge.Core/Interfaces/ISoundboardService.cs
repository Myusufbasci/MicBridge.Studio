namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// 3 favorili ses tahtası atama, temizleme ve ayar yönetimi servis arayüzü.
/// </summary>
public interface ISoundboardService
{
    Task<List<SoundboardSlot>> GetSlotsAsync();
    Task AssignAsync(int slotNumber, int audioTrackId);
    Task ClearAsync(int slotNumber);
    Task UpdateSlotSettingsAsync(SoundboardSlot slot);
}
