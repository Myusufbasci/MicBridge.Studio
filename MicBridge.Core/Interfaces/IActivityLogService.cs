namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Entities;
using MicBridge.Core.Enums;

/// <summary>
/// Sistem olay günlüğü yönetimi servis arayüzü.
/// </summary>
public interface IActivityLogService
{
    Task LogAsync(ActivityType actionType, string description, string? details = null, int? audioTrackId = null);
    Task<List<ActivityLog>> GetRecentAsync(int count);
}
