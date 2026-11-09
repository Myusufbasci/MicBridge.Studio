namespace MicBridge.Core.Dtos;

/// <summary>Bir etkinlik türünün toplam kayıt sayısı (örn. "Çalma": 12).</summary>
public record ActivityTypeCount(string Label, int Count);

/// <summary>Son etkinlikler listesinin bir satırı; zaman yerel saattir.</summary>
public record ActivityRow(DateTime Timestamp, string ActionLabel, string Description);

/// <summary>Kullanım istatistiği raporunun tüm verisi.</summary>
public record UsageReportData(
    IReadOnlyList<PlayStatistic> TopTracks,
    IReadOnlyList<ActivityTypeCount> ActivityCounts,
    IReadOnlyList<ActivityRow> RecentActivity);
