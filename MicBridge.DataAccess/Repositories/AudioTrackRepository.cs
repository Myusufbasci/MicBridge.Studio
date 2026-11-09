using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

public class AudioTrackRepository : Repository<AudioTrack>, IAudioTrackRepository
{
    public AudioTrackRepository(AppDbContext context) : base(context)
    {
    }

    public Task<List<AudioTrack>> GetAllWithDetailsAsync() =>
        Set.Include(t => t.Category).Include(t => t.Tags).OrderBy(t => t.Title).ToListAsync();

    public Task<List<AudioTrack>> GetByCategoryAsync(int categoryId) =>
        Set.Include(t => t.Category).Include(t => t.Tags)
            .Where(t => t.CategoryId == categoryId).OrderBy(t => t.Title).ToListAsync();

    public Task<AudioTrack?> GetByIdWithDetailsAsync(int id) =>
        Set.Include(t => t.Category).Include(t => t.Tags).FirstOrDefaultAsync(t => t.Id == id);
}
