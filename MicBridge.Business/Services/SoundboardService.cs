using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>Üç favori slotun atama, temizleme ve ayar işlemleri.</summary>
public class SoundboardService : ISoundboardService
{
    private readonly ISoundboardSlotRepository _slots;
    private readonly IRepository<AudioTrack> _tracks;
    private readonly IActivityLogService _activityLog;
    private readonly Dictionary<int, SoundboardSlot> _cache = new();

    public SoundboardService(ISoundboardSlotRepository slots, IRepository<AudioTrack> tracks, IActivityLogService activityLog)
    {
        _slots = slots;
        _tracks = tracks;
        _activityLog = activityLog;
    }

    public async Task<List<SoundboardSlot>> GetSlotsAsync()
    {
        var all = await _slots.GetAllWithTracksAsync();
        _cache.Clear();
        foreach (var slot in all) _cache[slot.SlotNumber] = slot;
        return all;
    }

    public async Task AssignAsync(int slotNumber, int audioTrackId)
    {
        EnsureSlotNumber(slotNumber);
        var track = await _tracks.GetByIdAsync(audioTrackId) ?? throw new EntityNotFoundException(nameof(AudioTrack), audioTrackId);
        var slot = await LoadOrCreateSlotAsync(slotNumber);

        if (slot.AudioTrackId == audioTrackId) return;
        if (slot.AudioTrackId != null)
            throw new SlotAlreadyAssignedException(slotNumber, $"Slot {slotNumber} dolu. Önce slotu temizleyin.");

        slot.AudioTrackId = track.Id;
        slot.AudioTrack = track;
        await SaveSlotAsync(slot);
        await _activityLog.LogAsync(ActivityType.Update, $"Slot {slotNumber} için ses atandı.", track.Title, track.Id);
    }

    public async Task ClearAsync(int slotNumber)
    {
        EnsureSlotNumber(slotNumber);
        var slot = await _slots.GetBySlotNumberAsync(slotNumber);
        if (slot?.AudioTrackId == null) return;

        slot.AudioTrackId = null;
        slot.AudioTrack = null;
        await SaveSlotAsync(slot);
        await _activityLog.LogAsync(ActivityType.Update, $"Slot {slotNumber} temizlendi.");
    }

    public async Task UpdateSlotSettingsAsync(SoundboardSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var hotkey = string.IsNullOrWhiteSpace(slot.HotkeyChord) ? null : slot.HotkeyChord.Trim();

        if (hotkey != null)
        {
            var current = await GetSlotsAsync();
            if (current.Any(s => s.Id != slot.Id && string.Equals(s.HotkeyChord, hotkey, StringComparison.OrdinalIgnoreCase)))
                throw new EntityValidationException($"'{hotkey}' kısayolu başka bir slotta kullanılıyor.", nameof(slot.HotkeyChord));
        }

        // Settings are copied onto the tracked row so a detached or stale object cannot overwrite the assigned track.
        var stored = await _slots.GetByIdAsync(slot.Id) ?? throw new EntityNotFoundException(nameof(SoundboardSlot), slot.Id);
        stored.HotkeyChord = hotkey;
        stored.Volume = slot.Volume;
        stored.TriggersDucking = slot.TriggersDucking;
        stored.Loop = slot.Loop;
        await SaveSlotAsync(stored);
        await _activityLog.LogAsync(ActivityType.Update, $"Slot {stored.SlotNumber} ayarları güncellendi.");
    }

    private async Task<SoundboardSlot> LoadOrCreateSlotAsync(int slotNumber)
    {
        var slot = await _slots.GetBySlotNumberAsync(slotNumber);
        if (slot != null) return slot;

        slot = new SoundboardSlot(slotNumber);
        await _slots.AddAsync(slot);
        return slot;
    }

    private async Task SaveSlotAsync(SoundboardSlot slot)
    {
        _slots.Update(slot);
        await _slots.SaveChangesAsync();
        _cache[slot.SlotNumber] = slot;
    }

    private static void EnsureSlotNumber(int slotNumber)
    {
        if (slotNumber < 1 || slotNumber > SoundboardSlot.MaxSlotNumber)
            throw new EntityValidationException($"Favori numarası 1 ile {SoundboardSlot.MaxSlotNumber} arasında olmalıdır.", nameof(slotNumber));
    }
}
