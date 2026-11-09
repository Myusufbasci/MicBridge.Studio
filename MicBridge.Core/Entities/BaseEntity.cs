namespace MicBridge.Core.Entities;

/// <summary>
/// Tüm veritabanı varlıkları için ortak temel sınıf.
/// Kimlik, zaman damgası ve durum alanlarını kapsüller.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Nesneye ait tek satırlık Türkçe özet bilgi döndürür. Çok biçimlilik (polymorphism) için sanal (virtual) metottur.
    /// </summary>
    public virtual string GetSummary() => $"Varlık ID: {Id}, Aktif: {IsActive}";
}
