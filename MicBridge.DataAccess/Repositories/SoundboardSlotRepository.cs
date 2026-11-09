using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Repositories;

public class SoundboardSlotRepository : Repository<SoundboardSlot>, ISoundboardSlotRepository
{
    public SoundboardSlotRepository(AppDbContext context) : base(context)
    {
    }

    public Task<List<SoundboardSlot>> GetAllWithTracksAsync() =>
        Set.Include(s => s.AudioTrack).OrderBy(s => s.SlotNumber).ToListAsync();

    public Task<SoundboardSlot?> GetBySlotNumberAsync(int slotNumber) =>
        Set.Include(s => s.AudioTrack).FirstOrDefaultAsync(s => s.SlotNumber == slotNumber);
}
