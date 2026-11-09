namespace MicBridge.Core.Exceptions;

/// <summary>
/// Ses seviyesi (volume) 0.0 ile 1.0 aralığının dışına çıktığında fırlatılır.
/// </summary>
public class InvalidAudioVolumeException : MicBridgeException
{
    /// <summary>
    /// Geçersiz ses seviyesi değeri.
    /// </summary>
    public float Volume { get; }

    public InvalidAudioVolumeException(float volume)
        : base($"Geçersiz ses seviyesi: {volume}. Ses seviyesi 0.0 ile 1.0 arasında olmalıdır.")
    {
        Volume = volume;
    }

    public InvalidAudioVolumeException(float volume, string userMessage)
        : base(userMessage)
    {
        Volume = volume;
    }
}
