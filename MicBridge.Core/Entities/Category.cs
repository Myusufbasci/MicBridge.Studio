namespace MicBridge.Core.Entities;

using MicBridge.Core.Exceptions;

/// <summary>
/// Ses parçalarını gruplamak için kullanılan kategori varlığı.
/// </summary>
public class Category : BaseEntity
{
    private string _name = string.Empty;

    /// <summary>
    /// Kategori adı. 2-50 karakter uzunluğunda olmalı ve boşluklardan arındırılmalıdır.
    /// </summary>
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Kategori adı boş olamaz.", nameof(Name));

            var trimmed = value.Trim();
            if (trimmed.Length < 2 || trimmed.Length > 50)
                throw new EntityValidationException("Kategori adı 2 ile 50 karakter arasında olmalıdır.", nameof(Name));

            _name = trimmed;
        }
    }

    public string? Description { get; set; }

    public string? IconKey { get; set; }

    public ICollection<AudioTrack> AudioTracks { get; set; } = new List<AudioTrack>();

    public Category()
    {
    }

    public Category(string name, string? description = null, string? iconKey = null)
    {
        Name = name;
        Description = description;
        IconKey = iconKey;
    }

    public override string GetSummary() => $"Kategori: {Name} (ID: {Id}, Aktif: {IsActive})";
}
