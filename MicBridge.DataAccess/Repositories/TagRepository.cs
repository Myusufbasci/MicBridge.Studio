using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

public class TagRepository : Repository<Tag>, ITagRepository
{
    public TagRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Tag> GetOrCreateAsync(string name)
    {
        var normalized = new Tag(name).Name; // the setter validates and normalises
        var tag = await Set.FirstOrDefaultAsync(t => t.Name == normalized)
                  ?? Set.Local.FirstOrDefault(t => t.Name == normalized); // added but not saved yet
        if (tag != null) return tag;

        tag = new Tag(normalized);
        await Set.AddAsync(tag);
        return tag;
    }
}
