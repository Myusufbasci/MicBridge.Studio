namespace MicBridge.Core.DTOs;

/// <summary>
/// Playback ranking item for the top-played audio tracks bar chart and report table.
/// </summary>
public sealed record TopTrackStatDto
{
    public int AudioTrackId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public string CategoryColorHex { get; init; } = "#10B981";
    public int PlayCount { get; init; }
    public double DurationSeconds { get; init; }
}
