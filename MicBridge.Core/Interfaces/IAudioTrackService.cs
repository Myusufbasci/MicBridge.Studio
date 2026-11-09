namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// Ses parçaları kütüphane ve içe aktarma iş mantığı servis arayüzü.
/// </summary>
public interface IAudioTrackService : IService<AudioTrack>
{
    Task<AudioTrack> ImportFileAsync(string path, int categoryId);
    Task<List<AudioTrack>> SearchAsync(string text);

    /// <summary>Parçanın etiketlerini verilen adlarla değiştirir; olmayan etiketleri oluşturur.</summary>
    Task SetTagsAsync(int trackId, IEnumerable<string> tagNames);

    /// <summary>Parçanın çalınma sayısını bir artırır ve parça kimliğiyle bir Play günlük kaydı yazar.</summary>
    Task RecordPlayAsync(int trackId, string? details = null);
}
