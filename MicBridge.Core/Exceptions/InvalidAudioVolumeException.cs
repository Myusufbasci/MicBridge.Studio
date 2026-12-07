namespace MicBridge.Core.Exceptions;

/// <summary>
/// Thrown when a track, slot, or mixer volume falls outside the valid normalized range [0.0, 1.0].
/// </summary>
public sealed class InvalidAudioVolumeException : MicBridgeException
{
    public float AttemptedVolume { get; }

    public InvalidAudioVolumeException(float attemptedVolume)
        : base($"Audio volume '{attemptedVolume:0.###}' is invalid. Volume must be between 0.0 and 1.0.", "INVALID_AUDIO_VOLUME")
    {
        AttemptedVolume = attemptedVolume;
    }

    public InvalidAudioVolumeException(float attemptedVolume, string message)
        : base(message, "INVALID_AUDIO_VOLUME")
    {
        AttemptedVolume = attemptedVolume;
    }
}
