using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>Olay günlüğünü yazar ve okur.</summary>
public class ActivityLogService : IActivityLogService
{
    private readonly IActivityLogRepository _repository;

    public ActivityLogService(IActivityLogRepository repository) => _repository = repository;

    public async Task LogAsync(ActivityType actionType, string description, string? details = null, int? audioTrackId = null)
    {
        await _repository.AddAsync(new ActivityLog(actionType, description, details, audioTrackId));
        await _repository.SaveChangesAsync();
    }

    public Task<List<ActivityLog>> GetRecentAsync(int count)
    {
        if (count <= 0)
            throw new EntityValidationException("Getirilecek kayıt sayısı sıfırdan büyük olmalıdır.", nameof(count));
        return _repository.GetRecentAsync(count);
    }

    public Task<List<PlayStatistic>> GetPlayStatisticsAsync() => _repository.GetPlayStatisticsAsync();

    public Task<Dictionary<ActivityType, int>> GetActionCountsAsync() => _repository.GetActionCountsAsync();
}
