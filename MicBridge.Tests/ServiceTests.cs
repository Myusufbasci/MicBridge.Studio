using Xunit;
using MicBridge.Business.Services;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.DataAccess;
using MicBridge.DataAccess.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.Tests;

/// <summary>Business services against real repositories on a private in-memory SQLite database.</summary>
public sealed class ServiceTests : IAsyncLifetime
{
    private sealed class FakeMetadataReader : IAudioMetadataReader
    {
        public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(3);
        public TimeSpan GetDuration(string path) => Duration;
    }

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly FakeMetadataReader _reader = new();
    private readonly List<string> _tempDirs = new();
    private AppDbContext _ctx = null!;
    private ActivityLogService _log = null!;
    private CategoryService _categories = null!;
    private AudioTrackService _tracks = null!;
    private SoundboardService _board = null!;
    private VoicePresetService _presets = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _ctx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await DbInitializer.InitializeAsync(_ctx);

        _log = new ActivityLogService(new ActivityLogRepository(_ctx));
        var trackRepo = new AudioTrackRepository(_ctx);
        _categories = new CategoryService(new Repository<Category>(_ctx), trackRepo, _log);
        _tracks = new AudioTrackService(trackRepo, new Repository<Category>(_ctx), new TagRepository(_ctx), _reader, _log);
        _board = new SoundboardService(new SoundboardSlotRepository(_ctx), new Repository<AudioTrack>(_ctx), _log);
        _presets = new VoicePresetService(new Repository<VoicePreset>(_ctx), _log);
    }

    public async Task DisposeAsync()
    {
        await _ctx.DisposeAsync();
        await _connection.DisposeAsync();
        foreach (var dir in _tempDirs) Directory.Delete(dir, true);
    }

    private string TempFile(string name)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        _tempDirs.Add(dir);
        var path = Path.Combine(dir, name);
        File.WriteAllBytes(path, new byte[2048]);
        return path;
    }

    private async Task<int> FirstCategoryIdAsync() => (await _ctx.Categories.FirstAsync()).Id;

    private async Task<AudioTrack> ImportAsync(string name = "retro_laser-blast_01.wav")
    {
        return await _tracks.ImportFileAsync(TempFile(name), await FirstCategoryIdAsync());
    }

    [Fact]
    public async Task Category_DuplicateName_IsRejectedCaseInsensitively()
    {
        var ex = await Assert.ThrowsAsync<EntityValidationException>(() => _categories.AddAsync(new Category("komik")));
        Assert.Equal("Bu isimde bir kategori zaten var.", ex.Message);

        await _categories.AddAsync(new Category("Yeni Kategori"));
        await Assert.ThrowsAsync<EntityValidationException>(() => _categories.AddAsync(new Category("yeni kategori")));
    }

    [Fact]
    public async Task Category_Update_KeepingOwnName_IsAllowed()
    {
        var category = (await _categories.GetAllAsync()).First();
        category.Description = "Yeni açıklama";
        await _categories.UpdateAsync(category);
        Assert.NotNull(category.UpdatedAt);
    }

    [Fact]
    public async Task Category_DeleteWithTracks_ThrowsValidationException_AndKeepsCategory()
    {
        var track = await ImportAsync();

        var ex = await Assert.ThrowsAsync<EntityValidationException>(() => _categories.DeleteAsync(track.CategoryId));
        Assert.Contains("ses", ex.Message);
        Assert.NotNull(await _ctx.Categories.FindAsync(track.CategoryId));
    }

    [Fact]
    public async Task Category_DeleteEmpty_WorksAndUnknownIdThrowsNotFound()
    {
        await _categories.AddAsync(new Category("Geçici"));
        var created = (await _categories.GetAllAsync()).Single(c => c.Name == "Geçici");
        await _categories.DeleteAsync(created.Id);
        Assert.Null(await _ctx.Categories.FindAsync(created.Id));

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _categories.DeleteAsync(9999));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _categories.GetByIdAsync(9999));
    }

    [Fact]
    public async Task Import_MissingFile_Throws()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".wav");
        await Assert.ThrowsAsync<AudioFileNotFoundException>(async () => _ = await _tracks.ImportFileAsync(missing, await FirstCategoryIdAsync()));
    }

    [Fact]
    public async Task Import_BadExtension_Throws()
    {
        var path = TempFile("notes.txt");
        await Assert.ThrowsAsync<EntityValidationException>(async () => _ = await _tracks.ImportFileAsync(path, await FirstCategoryIdAsync()));
    }

    [Fact]
    public async Task Import_ZeroOrTooLongDuration_Throws()
    {
        var path = TempFile("silent.wav");
        var categoryId = await FirstCategoryIdAsync();

        _reader.Duration = TimeSpan.Zero;
        await Assert.ThrowsAsync<EntityValidationException>(async () => _ = await _tracks.ImportFileAsync(path, categoryId));

        _reader.Duration = TimeSpan.FromSeconds(601);
        await Assert.ThrowsAsync<EntityValidationException>(async () => _ = await _tracks.ImportFileAsync(path, categoryId));
    }

    [Fact]
    public async Task Import_UnknownCategory_Throws()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(async () => _ = await _tracks.ImportFileAsync(TempFile("a.wav"), 9999));
    }

    [Fact]
    public async Task Import_ValidFile_SetsMetadataAndTitle()
    {
        _reader.Duration = TimeSpan.FromSeconds(4.5);
        var track = await ImportAsync("retro_laser-blast_01.WAV");

        Assert.Equal("retro laser blast 01", track.Title);
        Assert.Equal(4.5, track.DurationSeconds);
        Assert.Equal(2, track.FileSizeKb);
        Assert.Equal(AudioFormat.Wav, track.Format);
        Assert.True(track.Id > 0);
    }

    [Fact]
    public async Task Import_ReaderFailure_IsWrappedAsFriendlyError()
    {
        var failing = new AudioTrackService(new AudioTrackRepository(_ctx), new Repository<Category>(_ctx), new TagRepository(_ctx),
            new ThrowingReader(), _log);

        var ex = await Assert.ThrowsAsync<EntityValidationException>(async () => _ = await failing.ImportFileAsync(TempFile("bad.mp3"), await FirstCategoryIdAsync()));
        Assert.StartsWith("Ses dosyası okunamadı", ex.Message);
    }

    private sealed class ThrowingReader : IAudioMetadataReader
    {
        public TimeSpan GetDuration(string path) => throw new InvalidDataException("corrupt");
    }

    [Fact]
    public async Task Assign_ToOccupiedSlot_ThrowsUntilCleared()
    {
        var first = await ImportAsync("a.wav");
        var second = await ImportAsync("b.wav");

        await _board.AssignAsync(3, first.Id);
        await _board.AssignAsync(3, first.Id); // same track again is a no-op

        await Assert.ThrowsAsync<SlotAlreadyAssignedException>(() => _board.AssignAsync(3, second.Id));

        await _board.ClearAsync(3);
        await _board.AssignAsync(3, second.Id);
        Assert.Equal(second.Id, (await _board.GetSlotsAsync()).Single(s => s.SlotNumber == 3).AudioTrackId);
    }

    [Fact]
    public async Task Assign_InvalidSlotOrTrack_Throws()
    {
        var track = await ImportAsync();
        await Assert.ThrowsAsync<EntityValidationException>(() => _board.AssignAsync(0, track.Id));
        await Assert.ThrowsAsync<EntityValidationException>(() => _board.AssignAsync(33, track.Id));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _board.AssignAsync(1, 9999));
    }

    [Fact]
    public async Task SlotSettings_DuplicateHotkey_IsRejected_AndOwnHotkeyIsAllowed()
    {
        var slots = await _board.GetSlotsAsync();
        var one = slots.Single(s => s.SlotNumber == 1);
        var two = slots.Single(s => s.SlotNumber == 2);

        one.HotkeyChord = "Ctrl+F1";
        await _board.UpdateSlotSettingsAsync(one);
        await _board.UpdateSlotSettingsAsync(one); // re-saving its own hotkey is fine

        two.HotkeyChord = "ctrl+f1";
        await Assert.ThrowsAsync<EntityValidationException>(() => _board.UpdateSlotSettingsAsync(two));
    }

    [Fact]
    public async Task SlotSettings_Volume_IsPersisted()
    {
        var slot = (await _board.GetSlotsAsync()).Single(s => s.SlotNumber == 4);
        slot.Volume = 0.4f;
        slot.Loop = true;
        await _board.UpdateSlotSettingsAsync(slot);

        await using var check = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        var stored = await check.SoundboardSlots.AsNoTracking().SingleAsync(s => s.SlotNumber == 4);
        Assert.Equal(0.4f, stored.Volume);
        Assert.True(stored.Loop);
    }

    [Fact]
    public async Task Search_MatchesTitleCategoryAndTag_CaseInsensitively()
    {
        var track = await ImportAsync("retro_laser.wav");
        await ImportAsync("birthday_cheer.wav");
        await _tracks.SetTagsAsync(track.Id, new[] { "#SciFi", "scifi", " Weapon ", "" });

        var byTag = await _tracks.SearchAsync("SCIFI");
        Assert.Equal(track.Id, Assert.Single(byTag).Id);
        Assert.Equal(new[] { "scifi", "weapon" }, byTag[0].Tags.Select(t => t.Name).OrderBy(n => n));

        Assert.Single(await _tracks.SearchAsync("Retro"));
        Assert.Equal(2, (await _tracks.SearchAsync((await _ctx.Categories.FirstAsync()).Name.ToUpperInvariant())).Count);
        Assert.Empty(await _tracks.SearchAsync("yokboyle"));
    }

    [Fact]
    public async Task SetTags_ReplacesExistingTags_AndReusesTagRows()
    {
        var track = await ImportAsync();
        await _tracks.SetTagsAsync(track.Id, new[] { "a1", "b2" });
        await _tracks.SetTagsAsync(track.Id, new[] { "b2", "c3" });

        Assert.Equal(new[] { "b2", "c3" }, (await _tracks.SearchAsync("")).Single().Tags.Select(t => t.Name).OrderBy(n => n));
        Assert.Equal(1, await _ctx.Tags.CountAsync(t => t.Name == "b2"));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _tracks.SetTagsAsync(9999, new[] { "x1" }));
    }

    [Fact]
    public async Task VoicePreset_DuplicateName_IsRejected()
    {
        var existing = (await _presets.GetAllAsync()).First();
        await Assert.ThrowsAsync<EntityValidationException>(() => _presets.AddAsync(new VoicePreset(existing.PresetName.ToUpperInvariant())));

        await _presets.AddAsync(new VoicePreset("Benim Sesim"));
        Assert.Contains(await _presets.GetAllAsync(), p => p.PresetName == "Benim Sesim");
    }

    [Fact]
    public async Task ActivityLog_IsWrittenOnCreateUpdateDelete()
    {
        await _categories.AddAsync(new Category("Log Testi"));
        var created = (await _categories.GetAllAsync()).Single(c => c.Name == "Log Testi");
        created.Description = "x";
        await _categories.UpdateAsync(created);
        await _categories.DeleteAsync(created.Id);

        var recent = await _log.GetRecentAsync(10);
        Assert.Equal(new[] { ActivityType.Delete, ActivityType.Update, ActivityType.Create }, recent.Take(3).Select(l => l.ActionType));
        Assert.All(recent.Take(3), l => Assert.Contains("Kategori", l.Description));
    }

    [Fact]
    public async Task ActivityLog_RecentIsNewestFirstAndLimited_AndPlayStatisticsCount()
    {
        var a = await ImportAsync("a.wav");
        var b = await ImportAsync("b.wav");
        await _log.LogAsync(ActivityType.Play, "Çalındı", null, a.Id);
        await _log.LogAsync(ActivityType.Play, "Çalındı", null, b.Id);
        await _log.LogAsync(ActivityType.Play, "Çalındı", null, b.Id);
        await _log.LogAsync(ActivityType.Stop, "Durduruldu", null, a.Id);

        var recent = await _log.GetRecentAsync(2);
        Assert.Equal(2, recent.Count);
        Assert.Equal(ActivityType.Stop, recent[0].ActionType);

        var stats = await _log.GetPlayStatisticsAsync();
        Assert.Equal(2, stats.Count);
        Assert.Equal(b.Id, stats[0].AudioTrackId);
        Assert.Equal(2, stats[0].PlayCount);
        Assert.Equal(1, stats[1].PlayCount);

        await Assert.ThrowsAsync<EntityValidationException>(() => _log.GetRecentAsync(0));
    }

    [Fact]
    public async Task VoicePreset_UpdateWithDetachedCopy_DoesNotConflictWithTrackedRow()
    {
        var stored = new VoicePreset("Telsiz") { PitchShiftSemitones = 2 };
        await _presets.AddAsync(stored);

        // A dialog edits a copy loaded in another scope while this context still tracks the original row.
        var copy = new VoicePreset("Telsiz 2") { Id = stored.Id, CreatedAt = stored.CreatedAt, PitchShiftSemitones = -4 };
        await _presets.UpdateAsync(copy);

        var row = await _ctx.VoicePresets.AsNoTracking().SingleAsync(p => p.Id == stored.Id);
        Assert.Equal("Telsiz 2", row.PresetName);
        Assert.Equal(-4, row.PitchShiftSemitones);
        Assert.NotNull(row.UpdatedAt);
    }

    [Fact]
    public async Task RecordPlay_IncrementsPlayCount_AndWritesPlayLogWithTrackId()
    {
        var track = await ImportAsync("x.wav");
        await _tracks.RecordPlayAsync(track.Id, "Slot 1");
        await _tracks.RecordPlayAsync(track.Id);

        Assert.Equal(2, (await _ctx.AudioTracks.SingleAsync(t => t.Id == track.Id)).PlayCount);
        var stat = Assert.Single(await _log.GetPlayStatisticsAsync());
        Assert.Equal(track.Id, stat.AudioTrackId);
        Assert.Equal(2, stat.PlayCount);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _tracks.RecordPlayAsync(9999));
    }
}
