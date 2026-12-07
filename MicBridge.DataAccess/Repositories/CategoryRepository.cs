using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.DataAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

/// <summary>
/// Specialized repository for <see cref="Category"/> that eagerly loads its <see cref="AudioTrack"/> collection.
/// </summary>
public class CategoryRepository : Repository<Category>
{
    public CategoryRepository(AppDbContext context)
        : base(context)
    {
    }

    public override async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.AudioTracks)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public override async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.AudioTracks)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }
}
