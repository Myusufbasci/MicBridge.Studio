namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// Ses parçalarına özel sorguları içeren depo arayüzü.
/// </summary>
public interface IAudioTrackRepository : IRepository<AudioTrack>
{
    Task<List<AudioTrack>> GetAllWithDetailsAsync();
    Task<List<AudioTrack>> GetByCategoryAsync(int categoryId);
    Task<AudioTrack?> GetByIdWithDetailsAsync(int id);
}
