namespace MicBridge.Core.Interfaces;

using System.Linq.Expressions;
using MicBridge.Core.Entities;

/// <summary>
/// Veri erişim katmanı için genel (generic) depo arayüzü.
/// </summary>
/// <typeparam name="T">BaseEntity sınıfından türeyen varlık türü.</typeparam>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T e);
    void Update(T e);
    Task DeleteAsync(int id);
    Task<int> SaveChangesAsync();
}
