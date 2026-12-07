using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.DataAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

/// <summary>
/// Specialized repository for <see cref="AudioTrack"/> that eagerly loads its <see cref="Category"/>.
/// </summary>
public class AudioTrackRepository : Repository<AudioTrack>
{
    public AudioTrackRepository(AppDbContext context)
        : base(context)
    {
    }

    public override async Task<IReadOnlyList<AudioTrack>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.Category)
            .OrderBy(t => t.Title)
            .ToListAsync(cancellationToken);
    }

    public override async Task<AudioTrack?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public override async Task<IReadOnlyList<AudioTrack>> FindAsync(
        Expression<Func<AudioTrack, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.Category)
            .Where(predicate)
            .ToListAsync(cancellationToken);
    }

    public override async Task<AudioTrack?> FirstOrDefaultAsync(
        Expression<Func<AudioTrack, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.Category)
            .FirstOrDefaultAsync(predicate, cancellationToken);
    }
}
