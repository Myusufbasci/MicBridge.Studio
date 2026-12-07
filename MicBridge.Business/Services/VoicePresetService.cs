using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Manages manual and AI-generated voice DSP presets and applies them to the active audio engine.
/// </summary>
public sealed class VoicePresetService : BaseService<VoicePreset>, IVoicePresetService
{
    private readonly IAudioEngineService _audioEngine;

    public VoicePresetService(IUnitOfWork unitOfWork, IAudioEngineService audioEngine)
        : base(unitOfWork)
    {
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
    }

    public async Task<IReadOnlyList<VoicePreset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var presets = await UnitOfWork.VoicePresets.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return presets
            .OrderBy(p => p.PresetName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public Task<VoicePreset?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return FindByIdCoreAsync(id, cancellationToken);
    }

    public async Task<VoicePreset> CreateAsync(VoicePreset preset, CancellationToken cancellationToken = default)
    {
        EnsureNotNull(preset, nameof(VoicePreset), nameof(VoicePreset), "Voice preset cannot be null.");

        preset.PresetName = preset.PresetName;

        var existingPresets = await UnitOfWork.VoicePresets.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (existingPresets.Any(p => string.Equals(p.PresetName, preset.PresetName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(VoicePreset.PresetName),
                $"'{preset.PresetName}' adında bir ses preseti zaten mevcut.");
        }

        preset.CreatedAt = DateTime.UtcNow;
        await UnitOfWork.VoicePresets.AddAsync(preset, cancellationToken).ConfigureAwait(false);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            preset.IsAiGenerated ? ActivityActionType.AiPrompt : ActivityActionType.System,
            $"Ses preseti oluşturuldu: {preset.PresetName}",
            preset.GetSummary(),
            preset.Id,
            cancellationToken).ConfigureAwait(false);

        return preset;
    }

    public async Task<VoicePreset> UpdateAsync(VoicePreset preset, CancellationToken cancellationToken = default)
    {
        EnsureNotNull(preset, nameof(VoicePreset), nameof(VoicePreset), "Voice preset cannot be null.");
        EnsurePositiveId(preset.Id, nameof(VoicePreset));

        var existing = await UnitOfWork.VoicePresets.GetByIdAsync(preset.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(VoicePreset.Id),
                $"ID={preset.Id} olan ses preseti bulunamadı.");
        }

        var allPresets = await UnitOfWork.VoicePresets.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (allPresets.Any(p =>
                p.Id != preset.Id &&
                string.Equals(p.PresetName, preset.PresetName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(VoicePreset.PresetName),
                $"'{preset.PresetName}' adında başka bir ses preseti zaten mevcut.");
        }

        existing.PresetName = preset.PresetName;
        existing.Description = preset.Description;
        existing.PitchShiftSemitones = preset.PitchShiftSemitones;
        existing.GateThresholdDb = preset.GateThresholdDb;
        existing.EqLowGainDb = preset.EqLowGainDb;
        existing.EqMidGainDb = preset.EqMidGainDb;
        existing.EqHighGainDb = preset.EqHighGainDb;
        existing.LimiterThresholdDb = preset.LimiterThresholdDb;
        existing.IsAiGenerated = preset.IsAiGenerated;
        existing.IsActive = preset.IsActive;
        existing.Touch();

        UnitOfWork.VoicePresets.Update(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.System,
            $"Ses preseti güncellendi: {existing.PresetName}",
            existing.GetSummary(),
            existing.Id,
            cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(id, nameof(VoicePreset));

        var existing = await UnitOfWork.VoicePresets.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(VoicePreset.Id),
                $"ID={id} olan ses preseti bulunamadı.");
        }

        var deletedName = existing.PresetName;
        UnitOfWork.VoicePresets.Remove(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.System,
            $"Ses preseti silindi: {deletedName}",
            null,
            id,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<VoicePreset> ApplyPresetAsync(int presetId, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(presetId, nameof(VoicePreset));

        var preset = await UnitOfWork.VoicePresets.GetByIdAsync(presetId, cancellationToken).ConfigureAwait(false);
        if (preset is null)
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(VoicePreset.Id),
                $"ID={presetId} olan ses preseti bulunamadı.");
        }

        _audioEngine.ApplyVoicePreset(preset);

        await LogActivityAsync(
            ActivityActionType.PresetApplied,
            $"Ses preseti uygulandı: {preset.PresetName}",
            preset.GetSummary(),
            preset.Id,
            cancellationToken).ConfigureAwait(false);

        return preset;
    }
}
