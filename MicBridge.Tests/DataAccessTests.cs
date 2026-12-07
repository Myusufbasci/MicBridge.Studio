using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.DataAccess.Data;
using MicBridge.DataAccess.Repositories;
using MicBridge.DataAccess.Seed;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MicBridge.Tests;

public sealed class DataAccessTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _dbPath;
    private readonly string _samplesDir;

    public DataAccessTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "MicBridge_DataAccessTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
        _dbPath = Path.Combine(_tempRoot, "test_studio.db");
        _samplesDir = Path.Combine(_tempRoot, "samples");
    }

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task DbInitializer_SeedsExpectedEntities_AndValidWavFiles()
    {
        await using (var db = CreateContext())
        {
            await DbInitializer.InitializeAsync(db, _samplesDir);
            // Second call must be idempotent
            await DbInitializer.InitializeAsync(db, _samplesDir);
        }

        using var verifyDb = CreateContext();
        using var uow = new UnitOfWork(verifyDb);

        var categories = await uow.Categories.GetAllAsync();
        Assert.Equal(4, categories.Count);
        Assert.All(categories, c => Assert.NotEmpty(c.AudioTracks));

        var tracks = await uow.AudioTracks.GetAllAsync();
        Assert.Equal(9, tracks.Count);
        foreach (var track in tracks)
        {
            Assert.NotNull(track.Category);
            Assert.Equal("WAV", track.Format);
            Assert.True(track.DurationSeconds > 0);
            Assert.True(track.FileSizeKb > 0);
            Assert.True(File.Exists(track.FilePath), $"Missing WAV file: {track.FilePath}");

            // Verify RIFF / WAVE header
            var header = new byte[12];
            using (var fs = File.OpenRead(track.FilePath))
            {
                var read = await fs.ReadAsync(header, 0, header.Length);
                Assert.Equal(12, read);
            }

            Assert.Equal("RIFF", Encoding.ASCII.GetString(header, 0, 4));
            Assert.Equal("WAVE", Encoding.ASCII.GetString(header, 8, 4));
        }

        var slots = await uow.SoundboardSlots.GetAllAsync();
        Assert.Equal(12, slots.Count);

        for (int i = 0; i < 12; i++)
        {
            var slot = slots[i];
            Assert.Equal(i + 1, slot.SlotNumber);
            Assert.Equal($"F{i + 1}", slot.HotkeyChord);

            if (i < 3)
            {
                Assert.Equal(i + 1, slot.MobileFavoriteRank);
            }
            else
            {
                Assert.Null(slot.MobileFavoriteRank);
            }

            if (i < 9)
            {
                Assert.NotNull(slot.AudioTrackId);
                Assert.NotNull(slot.AudioTrack);
                Assert.NotNull(slot.AudioTrack!.Category);
            }
            else
            {
                Assert.Null(slot.AudioTrackId);
                Assert.Null(slot.AudioTrack);
            }
        }

        Assert.Equal(4, await uow.VoicePresets.CountAsync());
        Assert.Equal(6, await uow.ActivityLogs.CountAsync());
    }

    [Fact]
    public async Task DeletingTrackAssignedToSlot_SetsSlotAudioTrackIdToNull()
    {
        await using (var db = CreateContext())
        {
            await DbInitializer.InitializeAsync(db, _samplesDir);
        }

        int deletedTrackId;
        await using (var db = CreateContext())
        {
            using var uow = new UnitOfWork(db);
            var slot1 = await uow.SoundboardSlots.FirstOrDefaultAsync(s => s.SlotNumber == 1);
            Assert.NotNull(slot1);
            Assert.NotNull(slot1!.AudioTrackId);

            deletedTrackId = slot1.AudioTrackId!.Value;
            var track = await uow.AudioTracks.GetByIdAsync(deletedTrackId);
            Assert.NotNull(track);

            uow.AudioTracks.Remove(track!);
            await uow.SaveChangesAsync();
        }

        await using (var verifyDb = CreateContext())
        {
            using var uow = new UnitOfWork(verifyDb);
            var slot1After = await uow.SoundboardSlots.FirstOrDefaultAsync(s => s.SlotNumber == 1);
            Assert.NotNull(slot1After);
            Assert.Null(slot1After!.AudioTrackId);
            Assert.Null(slot1After.AudioTrack);

            var deletedTrack = await uow.AudioTracks.GetByIdAsync(deletedTrackId);
            Assert.Null(deletedTrack);
        }
    }

    [Fact]
    public async Task UnitOfWork_SupportsCrud_OnVoicePresetsAndActivityLogs()
    {
        await using (var db = CreateContext())
        {
            await DbInitializer.InitializeAsync(db, _samplesDir);
        }

        int presetId;
        await using (var db = CreateContext())
        {
            using var uow = new UnitOfWork(db);
            var preset = new VoicePreset
            {
                PresetName = "AI Uzay Kaptanı",
                Description = "Gemini tarafından üretilen uzay telsizi efekti.",
                PitchShiftSemitones = -2.5f,
                GateThresholdDb = -40.0f,
                EqLowGainDb = 2.0f,
                EqMidGainDb = 4.0f,
                EqHighGainDb = -3.0f,
                LimiterThresholdDb = -1.5f,
                IsAiGenerated = true
            };

            await uow.VoicePresets.AddAsync(preset);
            await uow.ActivityLogs.AddAsync(new ActivityLog
            {
                ActionType = ActivityActionType.AiPrompt,
                Description = "Yeni AI ses profili kaydedildi."
            });
            await uow.SaveChangesAsync();
            presetId = preset.Id;
        }

        await using (var db = CreateContext())
        {
            using var uow = new UnitOfWork(db);
            var loaded = await uow.VoicePresets.GetByIdAsync(presetId);
            Assert.NotNull(loaded);
            Assert.True(loaded!.IsAiGenerated);
            Assert.Equal("AI Uzay Kaptanı", loaded.PresetName);

            loaded.PitchShiftSemitones = -3.0f;
            uow.VoicePresets.Update(loaded);
            await uow.SaveChangesAsync();
            Assert.NotNull(loaded.UpdatedAt);
        }

        await using (var db = CreateContext())
        {
            using var uow = new UnitOfWork(db);
            var updated = await uow.VoicePresets.GetByIdAsync(presetId);
            Assert.NotNull(updated);
            Assert.Equal(-3.0f, updated!.PitchShiftSemitones);
        }
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempRoot))
        {
            try
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
            catch
            {
                // Best-effort cleanup on Windows
            }
        }
    }
}
