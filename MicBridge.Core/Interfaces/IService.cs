namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;

/// <summary>
/// İş mantığı katmanı için genel (generic) servis arayüzü.
/// </summary>
/// <typeparam name="T">BaseEntity sınıfından türeyen varlık türü.</typeparam>
public interface IService<T> where T : BaseEntity
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(int id);
}
