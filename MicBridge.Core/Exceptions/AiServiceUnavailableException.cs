namespace MicBridge.Core.Exceptions;

/// <summary>
/// Yapay zeka servisine (Gemini API) ulaşılamadığında veya hata alındığında fırlatılır.
/// </summary>
public class AiServiceUnavailableException : MicBridgeException
{
    public AiServiceUnavailableException(
        string userMessage = "Yapay zeka servisine erişilemiyor. Lütfen internet bağlantınızı veya API anahtarınızı kontrol edin.",
        Exception? innerException = null)
        : base(userMessage, innerException)
    {
    }
}
