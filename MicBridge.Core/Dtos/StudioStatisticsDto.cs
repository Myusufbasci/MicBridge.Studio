using System;
using System.Collections.Generic;

namespace MicBridge.Core.DTOs;

/// <summary>
/// Aggregated studio analytics powering DevExpress ChartControl dashboards and XtraReport exports.
/// </summary>
public sealed record StudioStatisticsDto
{
    public int TotalTracks { get; init; }
    public int TotalCategories { get; init; }
    public int AssignedSlots { get; init; }
    public int TotalSlots { get; init; } = 12;
    public int TotalVoicePresets { get; init; }
    public int AiGeneratedPresets { get; init; }
    public int TotalPlayCount { get; init; }
    public double TotalLibraryDurationSeconds { get; init; }
    public double TotalLibrarySizeKb { get; init; }
    public DateTime GeneratedAtUtc { get; init; } = DateTime.UtcNow;
    public IReadOnlyList<TopTrackStatDto> TopTracks { get; init; } = Array.Empty<TopTrackStatDto>();
    public IReadOnlyList<CategoryStatDto> CategoryBreakdown { get; init; } = Array.Empty<CategoryStatDto>();
}
