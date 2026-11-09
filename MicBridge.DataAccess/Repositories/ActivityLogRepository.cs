using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

public class ActivityLogRepository : Repository<ActivityLog>, IActivityLogRepository
{
    public ActivityLogRepository(AppDbContext context) : base(context)
    {
    }

    public Task<List<ActivityLog>> GetRecentAsync(int count) =>
        Set.AsNoTracking().OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id).Take(count).ToListAsync();

    public async Task<List<PlayStatistic>> GetPlayStatisticsAsync()
    {
        var rows = await Set.AsNoTracking()
            .Where(l => l.ActionType == ActivityType.Play && l.AudioTrackId != null)
            .GroupBy(l => new { l.AudioTrackId, l.AudioTrack!.Title })
            .Select(g => new { g.Key.AudioTrackId, g.Key.Title, Count = g.Count() })
            .ToListAsync();

        return rows.OrderByDescending(r => r.Count).ThenBy(r => r.Title)
            .Select(r => new PlayStatistic(r.AudioTrackId!.Value, r.Title, r.Count)).ToList();
    }

    public async Task<Dictionary<ActivityType, int>> GetActionCountsAsync()
    {
        var rows = await Set.AsNoTracking()
            .GroupBy(l => l.ActionType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => r.Type, r => r.Count);
    }
}
