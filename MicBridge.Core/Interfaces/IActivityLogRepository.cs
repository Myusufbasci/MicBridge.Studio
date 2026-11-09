namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;

/// <summary>
/// Aktivite günlüğüne özel sorguları içeren depo arayüzü.
/// </summary>
public interface IActivityLogRepository : IRepository<ActivityLog>
{
    Task<List<ActivityLog>> GetRecentAsync(int count);
    Task<List<PlayStatistic>> GetPlayStatisticsAsync();
}
