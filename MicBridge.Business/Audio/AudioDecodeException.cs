namespace MicBridge.Business.Audio;

using MicBridge.Core.Exceptions;

/// <summary>
/// Ses dosyası bulunduğu hâlde çözülemediğinde (bozuk dosya, desteklenmeyen biçim, aşırı uzunluk) fırlatılır.
/// </summary>
public class AudioDecodeException : MicBridgeException
{
    public string FilePath { get; }

    public AudioDecodeException(string filePath, string userMessage, Exception? innerException = null)
        : base(userMessage, innerException)
    {
        FilePath = filePath;
    }
}
