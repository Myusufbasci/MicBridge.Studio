namespace MicBridge.Core.Exceptions;

/// <summary>
/// Thrown when a domain entity property violates its encapsulation or invariant constraints.
/// </summary>
public sealed class EntityValidationException : MicBridgeException
{
    public string EntityName { get; }
    public string PropertyName { get; }

    public EntityValidationException(string entityName, string propertyName, string message)
        : base(message, "ENTITY_VALIDATION_ERROR")
    {
        EntityName = entityName;
        PropertyName = propertyName;
    }
}
