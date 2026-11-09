namespace MicBridge.Core.Exceptions;

/// <summary>
/// Varlık alanlarında kapsülleme (encapsulation) ve doğrulama kuralları ihlal edildiğinde fırlatılır.
/// </summary>
public class EntityValidationException : MicBridgeException
{
    /// <summary>
    /// Doğrulama hatasına neden olan özellik adı.
    /// </summary>
    public string? PropertyName { get; }

    public EntityValidationException(string userMessage, string? propertyName = null)
        : base(userMessage)
    {
        PropertyName = propertyName;
    }

    public EntityValidationException(string userMessage, Exception? innerException, string? propertyName = null)
        : base(userMessage, innerException)
    {
        PropertyName = propertyName;
    }
}
