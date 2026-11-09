using MicBridge.Business.Services;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.DataAccess;
using MicBridge.DataAccess.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MicBridge.Tests;

/// <summary>Report data shaping: pure row building plus the activity-count query on a real SQLite database.</summary>
public class ReportServiceTests
{
    private static AudioTrack Track(string title, string? category, double seconds, params string[] tags) =>
        new(title, "c:/a.wav", seconds, 10, AudioFormat.Mp3, 1)
        {
            Category = category == null ? null : new Category(category),
            Tags = tags.Select(t => new Tag(t)).ToList()
        };

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(59.4, "00:59")]
    [InlineData(61, "01:01")]
    [InlineData(3600, "1:00:00")]
    [InlineData(-5, "00:00")]
    public void FormatDuration_UsesMinutesAndHours(double seconds, string expected) =>
        Assert.Equal(expected, ReportService.FormatDuration(seconds));

    [Fact]
    public void BuildInventoryRows_SortsByCategoryThenTitle_AndFlattensTags()
    {
        var rows = ReportService.BuildInventoryRows(new[]
        {
            Track("Zil", "Komik", 5, "b", "a"),
            Track("Alkış", "Komik", 65),
            Track("Lazer", "Oyun Efektleri", 3),
            Track("Yetim", null, 7)
        });

        Assert.Equal(new[] { "Yetim", "Alkış", "Zil", "Lazer" }, rows.Select(r => r.Title));
        Assert.Equal("Kategorisiz", rows[0].CategoryName);
        Assert.Equal("#a, #b", rows[2].Tags);
        Assert.Equal("01:05", rows[1].DurationText);
        Assert.Equal("MP3", rows[1].Format);
    }

    [Fact]
    public void BuildUsageReport_LimitsRowsAndIncludesEveryActivityType()
    {
        var stats = Enumerable.Range(1, 15).Select(i => new PlayStatistic(i, $"Ses {i}", i)).ToList();
        var recent = Enumerable.Range(0, 30)
            .Select(i => new ActivityLog(ActivityType.Play, $"Olay {i}") { Timestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(i) })
            .ToList();
        var counts = new Dictionary<ActivityType, int> { [ActivityType.Play] = 7 };

        var data = ReportService.BuildUsageReport(stats, counts, recent);

        Assert.Equal(ReportService.TopTrackCount, data.TopTracks.Count);
        Assert.Equal(15, data.TopTracks[0].PlayCount);
        Assert.Equal(Enum.GetValues<ActivityType>().Length, data.ActivityCounts.Count);
        Assert.Equal(7, data.ActivityCounts.Single(c => c.Label == "Çalma").Count);
        Assert.Equal(0, data.ActivityCounts.Single(c => c.Label == "Silme").Count);
        Assert.Equal(ReportService.RecentActivityCount, data.RecentActivity.Count);
        Assert.Equal("Olay 29", data.RecentActivity[0].Description);
        Assert.Equal(recent[29].Timestamp.ToLocalTime(), data.RecentActivity[0].Timestamp);
    }

    [Fact]
    public async Task ActivityLogRepository_CountsRowsPerType()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var ctx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await DbInitializer.InitializeAsync(ctx);

        var log = new ActivityLogService(new ActivityLogRepository(ctx));
        await log.LogAsync(ActivityType.Play, "a");
        await log.LogAsync(ActivityType.Play, "b");
        await log.LogAsync(ActivityType.AiPrompt, "c");

        var counts = await log.GetActionCountsAsync();

        Assert.Equal(2, counts[ActivityType.Play]);
        Assert.Equal(1, counts[ActivityType.AiPrompt]);
        Assert.False(counts.ContainsKey(ActivityType.Stop));
    }
}
