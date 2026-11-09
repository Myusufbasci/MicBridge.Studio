namespace MicBridge.Core.Dtos;

using MicBridge.Core.Entities;

/// <summary>
/// Semantik yapay zeka ses araması için Gemini modeline gönderilen özet kütüphane öğesi DTO nesnesi.
/// </summary>
public record AudioTrackSearchItem(int Id, string Title, string? CategoryName, IReadOnlyList<string> Tags)
{
    /// <summary>Kategori ve etiketleri yüklenmiş bir ses parçasından özet öğe üretir.</summary>
    public static AudioTrackSearchItem From(AudioTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return new AudioTrackSearchItem(track.Id, track.Title, track.Category?.Name,
            track.Tags.Select(t => t.Name).OrderBy(n => n).ToList());
    }
}
