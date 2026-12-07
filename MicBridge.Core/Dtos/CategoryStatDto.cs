namespace MicBridge.Core.DTOs;

/// <summary>
/// Category-level aggregate metrics for pie/doughnut charts and studio reports.
/// </summary>
public sealed record CategoryStatDto
{
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string ColorHex { get; init; } = "#10B981";
    public int TrackCount { get; init; }
    public int TotalPlays { get; init; }
    public double TotalDurationSeconds { get; init; }
}
