using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using MicBridge.DataAccess.Data;

namespace MicBridge.DataAccess.Repositories;

/// <summary>
/// Coordinates atomic persistence across all repositories sharing a single <see cref="AppDbContext"/>.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();
    private bool _disposed;

    public UnitOfWork(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));

        Categories = new CategoryRepository(_context);
        AudioTracks = new AudioTrackRepository(_context);
        SoundboardSlots = new SoundboardSlotRepository(_context);
        VoicePresets = new Repository<VoicePreset>(_context);
        ActivityLogs = new Repository<ActivityLog>(_context);

        _repositories[typeof(Category)] = Categories;
        _repositories[typeof(AudioTrack)] = AudioTracks;
        _repositories[typeof(SoundboardSlot)] = SoundboardSlots;
        _repositories[typeof(VoicePreset)] = VoicePresets;
        _repositories[typeof(ActivityLog)] = ActivityLogs;
    }

    public IRepository<Category> Categories { get; }
    public IRepository<AudioTrack> AudioTracks { get; }
    public IRepository<SoundboardSlot> SoundboardSlots { get; }
    public IRepository<VoicePreset> VoicePresets { get; }
    public IRepository<ActivityLog> ActivityLogs { get; }

    public IRepository<T> Repository<T>() where T : BaseEntity
    {
        return (IRepository<T>)_repositories.GetOrAdd(typeof(T), _ => new Repository<T>(_context));
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _context.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
