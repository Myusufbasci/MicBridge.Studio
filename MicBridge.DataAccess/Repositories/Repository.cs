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
        // A tracked entity needs nothing more: change tracking writes only what changed, and its loaded
        // navigations are not re-marked as modified (Set.Update would overwrite them with stale values).
        if (Context.Entry(e).State != EntityState.Detached)
            return;

        // A detached copy (e.g. edited in a dialog) whose row is already tracked here, for example by a validation
        // query, would make Set.Update throw "another instance with the same key"; its values go onto the tracked one.
        var tracked = Set.Local.FirstOrDefault(x => x.Id == e.Id);
        if (tracked != null)
            Context.Entry(tracked).CurrentValues.SetValues(e);
        else
            Set.Update(e);
    }

    public virtual async Task DeleteAsync(int id)
    {
        var entity = await Set.FindAsync(id) ?? throw new EntityNotFoundException(typeof(T).Name, id);
        Set.Remove(entity);
    }

    public virtual Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
}
