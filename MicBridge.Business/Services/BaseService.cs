using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Abstract generic base service providing shared <see cref="IUnitOfWork"/> access,
/// validation helpers, and safe audit logging for all MicBridge Studio business services.
/// </summary>
public abstract class BaseService<T> where T : BaseEntity
{
    private const int MaxLogDescriptionLength = 300;

    protected IUnitOfWork UnitOfWork { get; }

    protected IRepository<T> Repository => UnitOfWork.Repository<T>();

    protected BaseService(IUnitOfWork unitOfWork)
    {
        UnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    protected virtual Task<T?> FindByIdCoreAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return Task.FromResult<T?>(null);
        }

        return Repository.GetByIdAsync(id, cancellationToken);
    }

    protected virtual Task<IReadOnlyList<T>> GetAllCoreAsync(CancellationToken cancellationToken = default)
    {
        return Repository.GetAllAsync(cancellationToken);
    }

    protected static TEntity EnsureNotNull<TEntity>(
        TEntity? entity,
        string entityName,
        string propertyName,
        string message) where TEntity : class
    {
        if (entity is null)
        {
            throw new EntityValidationException(entityName, propertyName, message);
        }

        return entity;
    }

    protected static void EnsurePositiveId(int id, string entityName, string propertyName = "Id")
    {
        if (id <= 0)
        {
            throw new EntityValidationException(entityName, propertyName, $"{entityName} ID must be greater than zero.");
        }
    }

    protected async Task LogActivityAsync(
        ActivityActionType actionType,
        string description,
        string? details = null,
        int? relatedEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var safeDescription = string.IsNullOrWhiteSpace(description)
            ? actionType.ToString()
            : description.Trim();

        if (safeDescription.Length > MaxLogDescriptionLength)
        {
            safeDescription = safeDescription[..(MaxLogDescriptionLength - 3)] + "...";
        }

        var log = new ActivityLog
        {
            Timestamp = DateTime.UtcNow,
            ActionType = actionType,
            Description = safeDescription,
            Details = details,
            RelatedEntityId = relatedEntityId
        };

        await UnitOfWork.ActivityLogs.AddAsync(log, cancellationToken).ConfigureAwait(false);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
