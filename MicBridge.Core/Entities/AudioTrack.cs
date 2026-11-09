namespace MicBridge.Core.Entities;

using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;

/// <summary>
/// Sistemde kayıtlı bir ses dosyasını ve metaverilerini temsil eden varlık.
/// </summary>
public class AudioTrack : BaseEntity
{
    private string _title = string.Empty;
    private string _filePath = string.Empty;
    private double _durationSeconds;
    private long _fileSizeKb;
    private int _playCount;

    /// <summary>
    /// Ses parçası başlığı. 1-100 karakter olmalıdır.
    /// </summary>
    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Ses parçası başlığı boş olamaz.", nameof(Title));

            var trimmed = value.Trim();
            if (trimmed.Length < 1 || trimmed.Length > 100)
                throw new EntityValidationException("Ses parçası başlığı 1 ile 100 karakter arasında olmalıdır.", nameof(Title));

            _title = trimmed;
        }
    }

    /// <summary>
    /// Ses dosyasının disk üzerindeki mutlak veya bağıl dosya yolu.
    /// </summary>
    public string FilePath
    {
        get => _filePath;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Dosya yolu boş olamaz.", nameof(FilePath));

            _filePath = value.Trim();
        }
    }

    /// <summary>
    /// Ses dosyasının saniye cinsinden süresi (> 0 ve <= 600 saniye / 10 dakika).
    /// </summary>
    public double DurationSeconds
    {
        get => _durationSeconds;
        set
        {
            if (value <= 0.0 || value > 600.0)
                throw new EntityValidationException("Ses süresi 0'dan büyük ve en fazla 600 saniye (10 dakika) olmalıdır.", nameof(DurationSeconds));

            _durationSeconds = value;
        }
    }

    /// <summary>
    /// Dosya boyutu (Kilobayt cinsinden, >= 0).
    /// </summary>
    public long FileSizeKb
    {
        get => _fileSizeKb;
        set
        {
            if (value < 0)
                throw new EntityValidationException("Dosya boyutu 0 veya daha büyük olmalıdır.", nameof(FileSizeKb));

            _fileSizeKb = value;
        }
    }

    /// <summary>
    /// Ses formatı (WAV, MP3, OGG vb.).
    /// </summary>
    public AudioFormat Format { get; set; } = AudioFormat.Wav;

    /// <summary>
    /// Bağlı olduğu kategorinin kimliği.
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Kategori navigasyon özelliği.
    /// </summary>
    public Category? Category { get; set; }

    /// <summary>
    /// Ses parçasına ait etiketler (Çoka-çok ilişki).
    /// </summary>
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();

    /// <summary>
    /// Bu parçanın atandığı soundboard slotları.
    /// </summary>
    public ICollection<SoundboardSlot> SoundboardSlots { get; set; } = new List<SoundboardSlot>();

    /// <summary>
    /// Ses parçasının toplam çalınma sayısı (>= 0).
    /// </summary>
    public int PlayCount
    {
        get => _playCount;
        set
        {
            if (value < 0)
                throw new EntityValidationException("Oynatma sayısı 0'dan küçük olamaz.", nameof(PlayCount));

            _playCount = value;
        }
    }

    public AudioTrack()
    {
    }

    public AudioTrack(string title, string filePath, double durationSeconds, long fileSizeKb, AudioFormat format, int categoryId)
    {
        Title = title;
        FilePath = filePath;
        DurationSeconds = durationSeconds;
        FileSizeKb = fileSizeKb;
        Format = format;
        CategoryId = categoryId;
    }

    public override string GetSummary() => $"Ses Parçası: {Title} ({DurationSeconds:F1} sn, {Format}, Oynatma: {PlayCount})";
}
