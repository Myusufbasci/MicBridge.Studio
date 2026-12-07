using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Business service contract for CRUD, search, playback accounting, and analytics on audio tracks.
/// </summary>
public interface IAudioTrackService
{
    Task<IReadOnlyList<AudioTrack>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AudioTrack?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AudioTrack>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AudioTrack>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<AudioTrack> CreateAsync(AudioTrack track, bool validateFileExists = true, CancellationToken cancellationToken = default);
    Task<AudioTrack> UpdateAsync(AudioTrack track, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task IncrementPlayCountAsync(int trackId, CancellationToken cancellationToken = default);
    Task<StudioStatisticsDto> GetStatisticsAsync(int topCount = 8, CancellationToken cancellationToken = default);
}
