namespace MicBridge.Core.Exceptions;

/// <summary>
/// İstenen veritabanı varlığı belirtilen kimlik (ID) ile bulunamadığında fırlatılır.
/// </summary>
public class EntityNotFoundException : MicBridgeException
{
    /// <summary>
    /// Bulunamayan varlığın sınıf / tür adı.
    /// </summary>
    public string EntityName { get; }

    /// <summary>
    /// Aranan varlığın kimliği.
    /// </summary>
    public object EntityId { get; }

    public EntityNotFoundException(string entityName, object entityId)
        : base($"{entityName} kaydı bulunamadı (ID: {entityId}).")
    {
        EntityName = entityName;
        EntityId = entityId;
    }
}
