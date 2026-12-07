namespace MicBridge.Core.DTOs;

/// <summary>
/// Live playback state and progress snapshot for an individual soundboard slot (1..12).
/// </summary>
public sealed record SlotPlaybackStateDto
{
    public int SlotNumber { get; init; }
    public bool IsPlaying { get; init; }
    public bool IsLooping { get; init; }
    public double PositionSeconds { get; init; }
    public double DurationSeconds { get; init; }
    public float ProgressRatio => DurationSeconds > 0
        ? (float)System.Math.Clamp(PositionSeconds / DurationSeconds, 0.0, 1.0)
        : 0f;
}
