using System;

namespace MicBridge.Core.Exceptions;

/// <summary>
/// Thrown when an audio track's backing media file cannot be found on disk.
/// </summary>
public sealed class AudioFileNotFoundException : MicBridgeException
{
    public string FilePath { get; }

    public AudioFileNotFoundException(string filePath)
        : base($"Audio file not found: '{filePath}'.", "AUDIO_FILE_NOT_FOUND")
    {
        FilePath = filePath;
    }

    public AudioFileNotFoundException(string filePath, string message)
        : base(message, "AUDIO_FILE_NOT_FOUND")
    {
        FilePath = filePath;
    }

    public AudioFileNotFoundException(string filePath, string message, Exception innerException)
        : base(message, innerException, "AUDIO_FILE_NOT_FOUND")
    {
        FilePath = filePath;
    }
}
