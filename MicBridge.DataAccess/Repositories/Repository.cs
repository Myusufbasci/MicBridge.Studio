using System.Linq.Expressions;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

/// <summary>
/// Tüm varlıklar için ortak CRUD işlemlerini sağlayan generic depo.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> Set;

    public Repository(AppDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id) => await Set.FindAsync(id);

    public virtual Task<List<T>> GetAllAsync() => Set.ToListAsync();

    public virtual Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) => Set.Where(predicate).ToListAsync();

    public virtual async Task AddAsync(T e) => await Set.AddAsync(e);

    public virtual void Update(T e)
    {
        e.UpdatedAt = DateTime.UtcNow;
        Set.Update(e);
    }

    public virtual async Task DeleteAsync(int id)
    {
        var entity = await Set.FindAsync(id) ?? throw new EntityNotFoundException(typeof(T).Name, id);
        Set.Remove(entity);
    }

    public virtual Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
}
