namespace MicBridge.Core.DTOs;

/// <summary>
/// Semantic sound search match returned by the AI assistant against the studio track catalog.
/// </summary>
public sealed record AiSearchResultDto
{
    public int AudioTrackId { get; init; }
    public string TrackTitle { get; init; } = string.Empty;
    public double ConfidenceScore { get; init; }
    public string MatchReason { get; init; } = string.Empty;
    public int? AssignedSlotNumber { get; init; }
}
