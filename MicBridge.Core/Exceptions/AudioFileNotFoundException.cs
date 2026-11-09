namespace MicBridge.Core.Exceptions;

/// <summary>
/// İstenen ses dosyası diskte bulunamadığında fırlatılır.
/// </summary>
public class AudioFileNotFoundException : MicBridgeException
{
    /// <summary>
    /// Bulunamayan ses dosyasının dosya yolu.
    /// </summary>
    public string FilePath { get; }

    public AudioFileNotFoundException(string filePath)
        : base($"Ses dosyası bulunamadı: {filePath}")
    {
        FilePath = filePath;
    }

    public AudioFileNotFoundException(string filePath, string userMessage)
        : base(userMessage)
    {
        FilePath = filePath;
    }
}
