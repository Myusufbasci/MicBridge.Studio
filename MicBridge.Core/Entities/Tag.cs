namespace MicBridge.Core.Entities;

using MicBridge.Core.Exceptions;

/// <summary>
/// Ses parçalarına atanan akıllı ve arama amaçlı etiket (Tag) varlığı.
/// </summary>
public class Tag : BaseEntity
{
    private string _name = string.Empty;

    /// <summary>
    /// Etiket adı. Küçük harfe dönüştürülür, baştaki '#' karakteri ve boşluklar temizlenir, 1-30 karakter olmalıdır.
    /// </summary>
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Etiket adı boş olamaz.", nameof(Name));

            var normalized = value.Trim().TrimStart('#').ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 30)
                throw new EntityValidationException("Etiket adı normalize edildikten sonra 1 ile 30 karakter arasında olmalıdır.", nameof(Name));

            _name = normalized;
        }
    }

    public ICollection<AudioTrack> AudioTracks { get; set; } = new List<AudioTrack>();

    public Tag()
    {
    }

    public Tag(string name)
    {
        Name = name;
    }

    public override string GetSummary() => $"Etiket: #{Name} (ID: {Id}, Aktif: {IsActive})";
}
