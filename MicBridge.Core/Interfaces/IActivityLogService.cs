namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;

/// <summary>
/// Sistem olay günlüğü yönetimi servis arayüzü.
/// </summary>
public interface IActivityLogService
{
    Task LogAsync(ActivityType actionType, string description, string? details = null, int? audioTrackId = null);
    Task<List<ActivityLog>> GetRecentAsync(int count);

    /// <summary>Ses parçası başına çalınma sayılarını, en çok çalınan başta olacak şekilde döndürür.</summary>
    Task<List<PlayStatistic>> GetPlayStatisticsAsync();

    /// <summary>Etkinlik türü başına toplam kayıt sayısını döndürür; hiç kaydı olmayan türler yer almaz.</summary>
    Task<Dictionary<ActivityType, int>> GetActionCountsAsync();
}
