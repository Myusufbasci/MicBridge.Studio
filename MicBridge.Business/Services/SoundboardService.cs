using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Manages the 12 Stream Deck-style soundboard slots, track assignments, playback triggering, and audit logging.
/// </summary>
public sealed class SoundboardService : BaseService<SoundboardSlot>, ISoundboardService
{
    private readonly IAudioEngineService _audioEngine;

    public SoundboardService(IUnitOfWork unitOfWork, IAudioEngineService audioEngine)
        : base(unitOfWork)
    {
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
    }

    public async Task<IReadOnlyList<SoundboardSlot>> GetAllSlotsAsync(CancellationToken cancellationToken = default)
    {
        var slots = await UnitOfWork.SoundboardSlots.GetAllAsync(cancellationToken).ConfigureAwait(false);
        await HydrateSlotsAsync(slots, cancellationToken).ConfigureAwait(false);

        return slots
            .OrderBy(s => s.SlotNumber)
            .ToList();
    }

    public async Task<SoundboardSlot?> GetSlotByNumberAsync(int slotNumber, CancellationToken cancellationToken = default)
    {
        ValidateSlotNumber(slotNumber);

        var slot = await UnitOfWork.SoundboardSlots
            .FirstOrDefaultAsync(s => s.SlotNumber == slotNumber, cancellationToken)
            .ConfigureAwait(false);

        if (slot is not null)
        {
            await HydrateSlotsAsync(new[] { slot }, cancellationToken).ConfigureAwait(false);
        }

        return slot;
    }

    public async Task<SoundboardSlot> AssignTrackAsync(
        int slotNumber,
        int audioTrackId,
        bool overwrite = true,
        string? customLabel = null,
        CancellationToken cancellationToken = default)
    {
        ValidateSlotNumber(slotNumber);
        EnsurePositiveId(audioTrackId, nameof(AudioTrack), nameof(SoundboardSlot.AudioTrackId));

        var track = await UnitOfWork.AudioTracks.GetByIdAsync(audioTrackId, cancellationToken).ConfigureAwait(false);
        if (track is null)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.AudioTrackId),
                $"ID={audioTrackId} olan ses kaydı bulunamadı.");
        }

        var slot = await UnitOfWork.SoundboardSlots
            .FirstOrDefaultAsync(s => s.SlotNumber == slotNumber, cancellationToken)
            .ConfigureAwait(false);

        var isNewSlot = false;
        if (slot is null)
        {
            slot = new SoundboardSlot
            {
                SlotNumber = slotNumber,
                HotkeyChord = $"F{slotNumber}",
                Volume = track.DefaultVolume,
                CreatedAt = DateTime.UtcNow
            };
            isNewSlot = true;
        }
        else if (slot.IsAssigned && !overwrite)
        {
            throw new SlotAlreadyAssignedException(slotNumber, slot.AudioTrackId);
        }

        slot.AudioTrackId = track.Id;
        slot.AudioTrack = track;
        slot.CustomLabel = customLabel;
        slot.Touch();

        if (isNewSlot)
        {
            await UnitOfWork.SoundboardSlots.AddAsync(slot, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            UnitOfWork.SoundboardSlots.Update(slot);
        }

        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.SlotAssigned,
            $"Slot #{slotNumber} atandı: {slot.DisplayLabel}",
            $"TrackId={track.Id}, Hotkey={slot.HotkeyChord}",
            slot.Id,
            cancellationToken).ConfigureAwait(false);

        return slot;
    }

    public async Task<SoundboardSlot> UpdateSlotSettingsAsync(
        SoundboardSlot slot,
        CancellationToken cancellationToken = default)
    {
        EnsureNotNull(slot, nameof(SoundboardSlot), nameof(SoundboardSlot), "Soundboard slot cannot be null.");
        ValidateSlotNumber(slot.SlotNumber);

        var existing = slot.Id > 0
            ? await UnitOfWork.SoundboardSlots.GetByIdAsync(slot.Id, cancellationToken).ConfigureAwait(false)
            : await UnitOfWork.SoundboardSlots
                .FirstOrDefaultAsync(s => s.SlotNumber == slot.SlotNumber, cancellationToken)
                .ConfigureAwait(false);

        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.SlotNumber),
                $"Slot #{slot.SlotNumber} bulunamadı.");
        }

        existing.CustomLabel = slot.CustomLabel;
        existing.HotkeyChord = slot.HotkeyChord;
        existing.Volume = slot.Volume;
        existing.TriggersDucking = slot.TriggersDucking;
        existing.Loop = slot.Loop;
        existing.AccentColorHex = slot.AccentColorHex;
        existing.MobileFavoriteRank = slot.MobileFavoriteRank;
        existing.IsActive = slot.IsActive;
        existing.Touch();

        UnitOfWork.SoundboardSlots.Update(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (_audioEngine.IsSlotPlaying(existing.SlotNumber))
        {
            _audioEngine.SetSlotVolume(existing.SlotNumber, existing.Volume);
        }

        await LogActivityAsync(
            ActivityActionType.System,
            $"Slot #{existing.SlotNumber} ayarları güncellendi",
            $"Vol={existing.Volume:P0}, Loop={existing.Loop}, Ducking={existing.TriggersDucking}",
            existing.Id,
            cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task<SoundboardSlot> ClearSlotAsync(int slotNumber, CancellationToken cancellationToken = default)
    {
        ValidateSlotNumber(slotNumber);

        var slot = await UnitOfWork.SoundboardSlots
            .FirstOrDefaultAsync(s => s.SlotNumber == slotNumber, cancellationToken)
            .ConfigureAwait(false);

        if (slot is null)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.SlotNumber),
                $"Slot #{slotNumber} bulunamadı.");
        }

        _audioEngine.StopSlot(slotNumber);

        slot.AudioTrackId = null;
        slot.AudioTrack = null;
        slot.CustomLabel = null;
        slot.Touch();

        UnitOfWork.SoundboardSlots.Update(slot);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.SlotCleared,
            $"Slot #{slotNumber} temizlendi",
            null,
            slot.Id,
            cancellationToken).ConfigureAwait(false);

        return slot;
    }

    public async Task<SoundboardSlot> TriggerSlotAsync(int slotNumber, CancellationToken cancellationToken = default)
    {
        ValidateSlotNumber(slotNumber);

        var slot = await GetSlotByNumberAsync(slotNumber, cancellationToken).ConfigureAwait(false);
        if (slot is null || !slot.IsAssigned || slot.AudioTrack is null)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.AudioTrackId),
                $"Slot #{slotNumber} boş olduğu için çalınamadı.");
        }

        if (!File.Exists(slot.AudioTrack.FilePath))
        {
            throw new AudioFileNotFoundException(slot.AudioTrack.FilePath);
        }

        await _audioEngine.PlaySlotAsync(slot, cancellationToken).ConfigureAwait(false);

        slot.AudioTrack.PlayCount += 1;
        slot.AudioTrack.Touch();
        UnitOfWork.AudioTracks.Update(slot.AudioTrack);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.Play,
            $"Slot #{slotNumber} çalındı: {slot.DisplayLabel}",
            $"TrackId={slot.AudioTrack.Id}, PlayCount={slot.AudioTrack.PlayCount}, Ducking={slot.TriggersDucking}",
            slot.AudioTrack.Id,
            cancellationToken).ConfigureAwait(false);

        return slot;
    }

    public async Task StopSlotAsync(int slotNumber, CancellationToken cancellationToken = default)
    {
        ValidateSlotNumber(slotNumber);

        _audioEngine.StopSlot(slotNumber);

        await LogActivityAsync(
            ActivityActionType.Stop,
            $"Slot #{slotNumber} durduruldu",
            null,
            slotNumber,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task StopAllAsync(CancellationToken cancellationToken = default)
    {
        _audioEngine.StopAll();

        await LogActivityAsync(
            ActivityActionType.Stop,
            "Tüm aktif soundboard slotları durduruldu",
            null,
            null,
            cancellationToken).ConfigureAwait(false);
    }

    private static void ValidateSlotNumber(int slotNumber)
    {
        if (slotNumber < SoundboardSlot.MinSlotNumber || slotNumber > SoundboardSlot.MaxSlotNumber)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.SlotNumber),
                $"Slot numarası {SoundboardSlot.MinSlotNumber} ile {SoundboardSlot.MaxSlotNumber} arasında olmalıdır (girilen: {slotNumber}).");
        }
    }

    private async Task HydrateSlotsAsync(IReadOnlyList<SoundboardSlot> slots, CancellationToken cancellationToken)
    {
        var needsTrack = slots.Where(s => s.AudioTrackId.HasValue && s.AudioTrack is null).ToList();
        if (needsTrack.Count > 0)
        {
            var tracks = await UnitOfWork.AudioTracks.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var trackMap = tracks.ToDictionary(t => t.Id);

            foreach (var slot in needsTrack)
            {
                if (slot.AudioTrackId.HasValue && trackMap.TryGetValue(slot.AudioTrackId.Value, out var track))
                {
                    slot.AudioTrack = track;
                }
            }
        }

        var tracksMissingCategory = slots
            .Select(s => s.AudioTrack)
            .Where(t => t is not null && t.Category is null && t.CategoryId > 0)
            .Cast<AudioTrack>()
            .ToList();

        if (tracksMissingCategory.Count > 0)
        {
            var categories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var categoryMap = categories.ToDictionary(c => c.Id);

            foreach (var track in tracksMissingCategory)
            {
                if (categoryMap.TryGetValue(track.CategoryId, out var category))
                {
                    track.Category = category;
                }
            }
        }
    }
}
