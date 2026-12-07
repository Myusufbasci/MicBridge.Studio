using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Records and queries persistent studio audit log entries.
/// </summary>
public sealed class ActivityLogService : BaseService<ActivityLog>, IActivityLogService
{
    public ActivityLogService(IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
    }

    public async Task<IReadOnlyList<ActivityLog>> GetRecentAsync(
        int count = 50,
        CancellationToken cancellationToken = default)
    {
        var takeCount = Math.Max(1, count);
        var logs = await UnitOfWork.ActivityLogs.GetAllAsync(cancellationToken).ConfigureAwait(false);

        return logs
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Take(takeCount)
            .ToList();
    }

    public async Task<ActivityLog> LogAsync(
        ActivityActionType actionType,
        string description,
        string? details = null,
        int? relatedEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var log = new ActivityLog
        {
            Timestamp = DateTime.UtcNow,
            ActionType = actionType,
            Description = description,
            Details = details,
            RelatedEntityId = relatedEntityId
        };

        await UnitOfWork.ActivityLogs.AddAsync(log, cancellationToken).ConfigureAwait(false);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return log;
    }

    public async Task ClearOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        var oldLogs = await UnitOfWork.ActivityLogs
            .FindAsync(l => l.Timestamp < cutoffUtc, cancellationToken)
            .ConfigureAwait(false);

        if (oldLogs.Count == 0)
        {
            return;
        }

        foreach (var log in oldLogs)
        {
            UnitOfWork.ActivityLogs.Remove(log);
        }

        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
