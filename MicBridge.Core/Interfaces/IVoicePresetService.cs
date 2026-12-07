using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Business service contract for managing and applying manual or AI-generated voice DSP presets.
/// </summary>
public interface IVoicePresetService
{
    Task<IReadOnlyList<VoicePreset>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<VoicePreset?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<VoicePreset> CreateAsync(VoicePreset preset, CancellationToken cancellationToken = default);
    Task<VoicePreset> UpdateAsync(VoicePreset preset, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<VoicePreset> ApplyPresetAsync(int presetId, CancellationToken cancellationToken = default);
}
