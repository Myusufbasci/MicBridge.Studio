using System;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Coordinates atomic persistence across repositories sharing a single database context.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<Category> Categories { get; }
    IRepository<AudioTrack> AudioTracks { get; }
    IRepository<SoundboardSlot> SoundboardSlots { get; }
    IRepository<VoicePreset> VoicePresets { get; }
    IRepository<ActivityLog> ActivityLogs { get; }

    IRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
