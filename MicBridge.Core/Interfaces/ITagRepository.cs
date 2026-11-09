namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// Etiketlere özel sorguları içeren depo arayüzü.
/// </summary>
public interface ITagRepository : IRepository<Tag>
{
    /// <summary>Adı normalize ederek etiketi bulur; yoksa yeni bir etiket ekler (kaydetmez).</summary>
    Task<Tag> GetOrCreateAsync(string name);
}
