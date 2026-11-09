using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Tüm varlık servisleri için ortak CRUD akışı: doğrula, kaydet, günlüğe yaz.
/// Alt sınıflar <see cref="ValidateAsync"/> ve <see cref="BeforeDeleteAsync"/> ile kurallarını ekler.
/// </summary>
public abstract class BaseService<T> : IService<T> where T : BaseEntity
{
    protected readonly IRepository<T> Repository;
    protected readonly IActivityLogService ActivityLog;

    protected BaseService(IRepository<T> repository, IActivityLogService activityLog)
    {
        Repository = repository;
        ActivityLog = activityLog;
    }

    /// <summary>Günlük mesajlarında kullanılan Türkçe varlık adı (örn. "Kategori").</summary>
    protected abstract string EntityLabel { get; }

    public virtual Task<List<T>> GetAllAsync() => Repository.GetAllAsync();

    public virtual async Task<T?> GetByIdAsync(int id) =>
        await Repository.GetByIdAsync(id) ?? throw new EntityNotFoundException(typeof(T).Name, id);

    public virtual async Task AddAsync(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await ValidateAsync(entity);
        await Repository.AddAsync(entity);
        await Repository.SaveChangesAsync();
        await ActivityLog.LogAsync(ActivityType.Create, $"{EntityLabel} oluşturuldu.", entity.GetSummary());
    }

    public virtual async Task UpdateAsync(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await ValidateAsync(entity);
        Repository.Update(entity);
        await Repository.SaveChangesAsync();
        await ActivityLog.LogAsync(ActivityType.Update, $"{EntityLabel} güncellendi.", entity.GetSummary());
    }

    public virtual async Task DeleteAsync(int id)
    {
        var entity = await GetByIdAsync(id) ?? throw new EntityNotFoundException(typeof(T).Name, id);
        await BeforeDeleteAsync(entity);
        var summary = entity.GetSummary();
        await Repository.DeleteAsync(id);
        await Repository.SaveChangesAsync();
        await ActivityLog.LogAsync(ActivityType.Delete, $"{EntityLabel} silindi.", summary);
    }

    /// <summary>Ekleme ve güncellemeden önce çalışır; kural ihlalinde <see cref="EntityValidationException"/> fırlatmalıdır.</summary>
    protected virtual Task ValidateAsync(T entity) => Task.CompletedTask;

    /// <summary>Silmeden önce çalışır; silmeyi engellemek için istisna fırlatabilir.</summary>
    protected virtual Task BeforeDeleteAsync(T entity) => Task.CompletedTask;
}
