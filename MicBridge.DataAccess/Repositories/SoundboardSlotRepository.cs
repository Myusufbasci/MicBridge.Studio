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
/// Specialized repository for <see cref="SoundboardSlot"/> that eagerly loads assigned tracks
/// and their categories, ordered by <see cref="SoundboardSlot.SlotNumber"/>.
/// </summary>
public class SoundboardSlotRepository : Repository<SoundboardSlot>
{
    public SoundboardSlotRepository(AppDbContext context)
        : base(context)
    {
    }

    public override async Task<IReadOnlyList<SoundboardSlot>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.AudioTrack)
                .ThenInclude(t => t!.Category)
            .OrderBy(s => s.SlotNumber)
            .ToListAsync(cancellationToken);
    }

    public override async Task<SoundboardSlot?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.AudioTrack)
                .ThenInclude(t => t!.Category)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public override async Task<IReadOnlyList<SoundboardSlot>> FindAsync(
        Expression<Func<SoundboardSlot, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.AudioTrack)
                .ThenInclude(t => t!.Category)
            .Where(predicate)
            .OrderBy(s => s.SlotNumber)
            .ToListAsync(cancellationToken);
    }

    public override async Task<SoundboardSlot?> FirstOrDefaultAsync(
        Expression<Func<SoundboardSlot, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.AudioTrack)
                .ThenInclude(t => t!.Category)
            .OrderBy(s => s.SlotNumber)
            .FirstOrDefaultAsync(predicate, cancellationToken);
    }
}
