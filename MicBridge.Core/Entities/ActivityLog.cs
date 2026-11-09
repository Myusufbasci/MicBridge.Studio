namespace MicBridge.Core.Entities;

using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;

/// <summary>
/// Sistemde gerçekleşen kullanıcı veya ses olaylarını kaydeden aktivite günlüğü varlığı.
/// </summary>
public class ActivityLog : BaseEntity
{
    private string _description = string.Empty;

    /// <summary>
    /// Olayın gerçekleştiği zaman damgası (UTC).
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gerçekleşen aktivitenin türü.
    /// </summary>
    public ActivityType ActionType { get; set; } = ActivityType.Play;

    /// <summary>
    /// Olay açıklaması (zorunludur).
    /// </summary>
    public string Description
    {
        get => _description;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Açıklama boş olamaz.", nameof(Description));

            _description = value.Trim();
        }
    }

    /// <summary>
    /// Olayla ilgili ek teknik veya kullanıcı detayları.
    /// </summary>
    public string? Details { get; set; }

    /// <summary>
    /// İlgili ses parçasının kimliği (isteğe bağlı).
    /// </summary>
    public int? AudioTrackId { get; set; }

    /// <summary>
    /// İlgili ses parçası navigasyon özelliği.
    /// </summary>
    public AudioTrack? AudioTrack { get; set; }

    public ActivityLog()
    {
    }

    public ActivityLog(ActivityType actionType, string description, string? details = null, int? audioTrackId = null)
    {
        ActionType = actionType;
        Description = description;
        Details = details;
        AudioTrackId = audioTrackId;
    }

    public override string GetSummary() => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {ActionType}: {Description}";
}
