using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

public class CategoryRepository : Repository<Category>
{
    public CategoryRepository(AppDbContext context) : base(context)
    {
    }

    /// <summary>Her kategoriyi, içindeki ses sayısıyla birlikte döndürür.</summary>
    public async Task<List<(Category Category, int TrackCount)>> GetWithTrackCountsAsync()
    {
        var rows = await Set.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { Category = c, TrackCount = c.AudioTracks.Count })
            .ToListAsync();
        return rows.Select(r => (r.Category, r.TrackCount)).ToList();
    }
}
