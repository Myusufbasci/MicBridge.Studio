using System;

namespace MicBridge.Core.DTOs;

/// <summary>
/// Real-time audio level telemetry published by the NAudio engine to drive LED VU meters.
/// Levels are normalized to [0.0, 1.0].
/// </summary>
public sealed record AudioMeterReadingDto
{
    public float InputPeak { get; init; }
    public float InputRms { get; init; }
    public float OutputPeak { get; init; }
    public float OutputRms { get; init; }
    public bool IsDuckingActive { get; init; }
    public bool IsClipping { get; init; }
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
}
