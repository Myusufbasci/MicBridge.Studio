using Xunit;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.DataAccess;
using MicBridge.DataAccess.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.Tests;

/// <summary>Runs every test against a private in-memory SQLite database built from the real migrations.</summary>
public sealed class DataAccessTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await using var ctx = NewContext();
        await DbInitializer.InitializeAsync(ctx);
    }

    public async Task DisposeAsync() => await _connection.DisposeAsync();

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private async Task<AudioTrack> AddTrackAsync(AppDbContext ctx, string title = "Lazer")
    {
        var category = await ctx.Categories.FirstAsync();
        var track = new AudioTrack(title, "C:\\sounds\\a.wav", 2.5, 40, AudioFormat.Wav, category.Id);
        ctx.AudioTracks.Add(track);
        await ctx.SaveChangesAsync();
        return track;
    }

    [Fact]
    public async Task Seed_CreatesDefaultData_AndIsIdempotent()
    {
        await using var ctx = NewContext();
        await DbInitializer.InitializeAsync(ctx);

        Assert.Equal(4, await ctx.Categories.CountAsync());
        Assert.Equal(3, await ctx.SoundboardSlots.CountAsync());
        Assert.Equal(4, await ctx.VoicePresets.CountAsync());
        Assert.Equal(0, await ctx.AudioTracks.CountAsync());
    }

    [Fact]
    public async Task Initialize_RemovesSlotsAboveThree_AndRestoresFavoriteHotkeys()
    {
        // An older database with the 32-slot grid: extra rows and a custom hotkey on favourite 2.
        await using (var old = NewContext())
        {
            for (var n = 4; n <= 32; n++)
                await old.Database.ExecuteSqlRawAsync(
                    "INSERT INTO SoundboardSlots (SlotNumber, Volume, TriggersDucking, Loop, CreatedAt, IsActive) " +
                    $"VALUES ({n}, 1.0, 0, 0, '2026-01-01 00:00:00', 1)");
            await old.Database.ExecuteSqlRawAsync("UPDATE SoundboardSlots SET HotkeyChord = 'F5' WHERE SlotNumber = 2");
            await old.Database.ExecuteSqlRawAsync("DELETE FROM SoundboardSlots WHERE SlotNumber = 3");
        }

        await using var ctx = NewContext();
        await DbInitializer.InitializeAsync(ctx);

        var slots = await ctx.SoundboardSlots.AsNoTracking().OrderBy(s => s.SlotNumber).ToListAsync();
        Assert.Equal(new[] { 1, 2, 3 }, slots.Select(s => s.SlotNumber));
        Assert.Equal(new[] { "Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3" }, slots.Select(s => s.HotkeyChord));
    }

    [Fact]
    public async Task Repository_AddGetUpdateDelete_RoundTrip()
    {
        await using var ctx = NewContext();
        var repo = new Repository<Category>(ctx);

        var category = new Category("Test Kategori");
        await repo.AddAsync(category);
        await repo.SaveChangesAsync();

        var loaded = await repo.GetByIdAsync(category.Id);
        Assert.NotNull(loaded);

        loaded!.Description = "Güncellendi";
        repo.Update(loaded);
        await repo.SaveChangesAsync();
        Assert.NotNull(loaded.UpdatedAt);
        Assert.Single(await repo.FindAsync(c => c.Description == "Güncellendi"));

        await repo.DeleteAsync(category.Id);
        await repo.SaveChangesAsync();
        Assert.Null(await repo.GetByIdAsync(category.Id));
    }

    [Fact]
    public async Task Repository_Delete_UnknownId_Throws()
    {
        await using var ctx = NewContext();
        await Assert.ThrowsAsync<EntityNotFoundException>(() => new Repository<Category>(ctx).DeleteAsync(9999));
    }

    [Fact]
    public async Task DeletingTrack_SetsSlotTrackIdToNull()
    {
        int trackId;
        await using (var ctx = NewContext())
        {
            var track = await AddTrackAsync(ctx);
            trackId = track.Id;
            var slot = await ctx.SoundboardSlots.FirstAsync(s => s.SlotNumber == 1);
            slot.AudioTrackId = trackId;
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = NewContext())
        {
            var repo = new AudioTrackRepository(ctx);
            await repo.DeleteAsync(trackId);
            await repo.SaveChangesAsync();
        }

        await using var check = NewContext();
        var reloaded = await new SoundboardSlotRepository(check).GetBySlotNumberAsync(1);
        Assert.NotNull(reloaded);
        Assert.Null(reloaded!.AudioTrackId);
    }

    [Fact]
    public async Task DeletingCategoryWithTracks_Throws()
    {
        int categoryId;
        await using (var setup = NewContext())
            categoryId = (await AddTrackAsync(setup)).CategoryId;

        // Fresh context: the track is not tracked, so the database itself enforces the RESTRICT rule.
        await using var ctx = NewContext();
        var repo = new CategoryRepository(ctx);
        await repo.DeleteAsync(categoryId);
        await Assert.ThrowsAsync<DbUpdateException>(() => repo.SaveChangesAsync());
    }

    [Fact]
    public async Task CategoryTrackCounts_AreReported()
    {
        await using var ctx = NewContext();
        await AddTrackAsync(ctx);

        var counts = await new CategoryRepository(ctx).GetWithTrackCountsAsync();
        Assert.Equal(4, counts.Count);
        Assert.Equal(1, counts.Sum(c => c.TrackCount));
    }

    [Fact]
    public async Task TagLink_PersistsAndReloads()
    {
        int trackId;
        await using (var ctx = NewContext())
        {
            var track = await AddTrackAsync(ctx);
            trackId = track.Id;
            var tags = await ctx.Tags.Where(t => t.Name == "laser" || t.Name == "retro").ToListAsync();
            foreach (var tag in tags) track.Tags.Add(tag);
            await ctx.SaveChangesAsync();
        }

        await using var check = NewContext();
        var loaded = (await new AudioTrackRepository(check).GetAllWithDetailsAsync()).Single(t => t.Id == trackId);
        Assert.Equal(new[] { "laser", "retro" }, loaded.Tags.Select(t => t.Name).OrderBy(n => n));
        Assert.NotNull(loaded.Category);
    }

    [Fact]
    public async Task SlotVolume_RoundTrips()
    {
        await using (var ctx = NewContext())
        {
            var slot = await ctx.SoundboardSlots.FirstAsync(s => s.SlotNumber == 2);
            slot.Volume = 0.35f;
            await ctx.SaveChangesAsync();
        }

        await using var check = NewContext();
        var reloaded = await check.SoundboardSlots.AsNoTracking().FirstAsync(s => s.SlotNumber == 2);
        Assert.Equal(0.35f, reloaded.Volume);
        Assert.Equal(1.0f, (await check.SoundboardSlots.AsNoTracking().FirstAsync(s => s.SlotNumber == 3)).Volume);
    }
}
