using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Business service contract for recording and querying studio activity logs.
/// </summary>
public interface IActivityLogService
{
    Task<IReadOnlyList<ActivityLog>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default);
    Task<ActivityLog> LogAsync(
        ActivityActionType actionType,
        string description,
        string? details = null,
        int? relatedEntityId = null,
        CancellationToken cancellationToken = default);
    Task ClearOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
}
