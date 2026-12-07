namespace MicBridge.Core.DTOs;

/// <summary>
/// Represents an audio capture (input) or playback/virtual cable (output) endpoint.
/// </summary>
public sealed record AudioDeviceDto
{
    public string DeviceId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsInput { get; init; }
    public bool IsDefault { get; init; }
    public bool IsVirtualCable { get; init; }
    public int DeviceNumber { get; init; } = -1;

    public override string ToString() => IsVirtualCable ? $"{Name} [Virtual Cable]" : Name;
}
