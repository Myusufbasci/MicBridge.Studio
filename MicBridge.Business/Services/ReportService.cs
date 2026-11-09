using System.Globalization;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Rapor verisini hazırlar: varlıkları düz DTO satırlarına çevirir ve istatistikleri özetler.
/// Şekillendirme mantığı statik ve saf tutulur; böylece veritabanı olmadan test edilebilir.
/// </summary>
public class ReportService : IReportService
{
    public const int TopTrackCount = 10;
    public const int RecentActivityCount = 20;

    private static readonly StringComparer TurkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), true);

    private readonly IAudioTrackService _tracks;
    private readonly IActivityLogService _activityLog;

    public ReportService(IAudioTrackService tracks, IActivityLogService activityLog)
    {
        _tracks = tracks;
        _activityLog = activityLog;
    }

    public async Task<List<LibraryInventoryRow>> GetLibraryInventoryAsync() =>
        BuildInventoryRows(await _tracks.SearchAsync(string.Empty));

    public async Task<UsageReportData> GetUsageReportAsync()
    {
        // Sequential awaits: the repositories of one scope share a single DbContext.
        var stats = await _activityLog.GetPlayStatisticsAsync();
        var counts = await _activityLog.GetActionCountsAsync();
        var recent = await _activityLog.GetRecentAsync(RecentActivityCount);
        return BuildUsageReport(stats, counts, recent);
    }

    /// <summary>Kategori ve etiketleri yüklenmiş parçaları kategoriye, sonra başlığa göre sıralı satırlara çevirir.</summary>
    public static List<LibraryInventoryRow> BuildInventoryRows(IEnumerable<AudioTrack> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        return tracks
            .Select(t => new LibraryInventoryRow(
                t.Category?.Name ?? "Kategorisiz",
                t.Title,
                string.Join(", ", t.Tags.Select(g => "#" + g.Name).OrderBy(n => n, TurkishOrder)),
                t.DurationSeconds,
                FormatDuration(t.DurationSeconds),
                t.Format.ToString().ToUpperInvariant(),
                t.FileSizeKb,
                t.PlayCount))
            .OrderBy(r => r.CategoryName, TurkishOrder)
            .ThenBy(r => r.Title, TurkishOrder)
            .ToList();
    }

    /// <summary>İstatistikleri rapor sınırlarına indirger: ilk 10 parça, her etkinlik türü ve son 20 kayıt.</summary>
    public static UsageReportData BuildUsageReport(
        IEnumerable<PlayStatistic> stats,
        IReadOnlyDictionary<ActivityType, int> counts,
        IEnumerable<ActivityLog> recent)
    {
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(counts);
        ArgumentNullException.ThrowIfNull(recent);

        var top = stats.OrderByDescending(s => s.PlayCount).ThenBy(s => s.Title, TurkishOrder)
            .Take(TopTrackCount).ToList();
        var byType = Enum.GetValues<ActivityType>()
            .Select(t => new ActivityTypeCount(ActionLabel(t), counts.GetValueOrDefault(t)))
            .ToList();
        var last = recent.OrderByDescending(l => l.Timestamp).Take(RecentActivityCount)
            // Timestamps are stored as UTC; the report shows the user's local time.
            .Select(l => new ActivityRow(DateTime.SpecifyKind(l.Timestamp, DateTimeKind.Utc).ToLocalTime(), ActionLabel(l.ActionType), l.Description))
            .ToList();
        return new UsageReportData(top, byType, last);
    }

    /// <summary>Saniyeyi "dd:ss" (bir saat ve üzeri için "ss:dd:ss") biçimine çevirir.</summary>
    public static string FormatDuration(double seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Round(Math.Max(0, seconds)));
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes:00}:{t.Seconds:00}";
    }

    public static string ActionLabel(ActivityType type) => type switch
    {
        ActivityType.Play => "Çalma",
        ActivityType.Stop => "Durdurma",
        ActivityType.Create => "Oluşturma",
        ActivityType.Update => "Güncelleme",
        ActivityType.Delete => "Silme",
        ActivityType.AiPrompt => "AI İsteği",
        _ => type.ToString()
    };
}
