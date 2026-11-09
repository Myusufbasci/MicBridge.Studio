namespace MicBridge.Core.Exceptions;

/// <summary>
/// MicBridge Studio sistemine ait tüm özel istisnaların türediği soyut temel sınıf.
/// Kullanıcı arayüzünde doğrudan gösterilmeye uygun Türkçe bir hata mesajı taşır.
/// </summary>
public abstract class MicBridgeException : Exception
{
    /// <summary>
    /// Kullanıcıya gösterilecek Türkçe açıklayıcı hata mesajı.
    /// </summary>
    public string UserMessage { get; }

    protected MicBridgeException(string userMessage)
        : base(userMessage)
    {
        UserMessage = userMessage;
    }

    protected MicBridgeException(string userMessage, Exception? innerException)
        : base(userMessage, innerException)
    {
        UserMessage = userMessage;
    }

    protected MicBridgeException(string message, string userMessage)
        : base(message)
    {
        UserMessage = userMessage;
    }

    protected MicBridgeException(string message, string userMessage, Exception? innerException)
        : base(message, innerException)
    {
        UserMessage = userMessage;
    }
}
