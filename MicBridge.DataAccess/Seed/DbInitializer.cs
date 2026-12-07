using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.DataAccess.Data;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess.Seed;

/// <summary>
/// Ensures the SQLite schema is created, starter studio WAV files exist on disk,
/// and initial categories, tracks, 12 soundboard slots, voice presets, and activity logs are seeded.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(
        AppDbContext db,
        string samplesDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        await db.Database.EnsureCreatedAsync(cancellationToken);

        var samples = SampleAudioGenerator.EnsureSamplesGenerated(samplesDirectory);

        if (await db.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        // 1. Seed 4 Categories
        var catReactions = new Category
        {
            Name = "Reaksiyonlar",
            Description = "Zafer, alkış ve komedi reaksiyon efektleri.",
            ColorHex = "#10B981",
            IconKey = "sparkle"
        };
        var catGaming = new Category
        {
            Name = "Oyun Efektleri",
            Description = "Lazer, güçlendirme ve aksiyon oyun sesleri.",
            ColorHex = "#3B82F6",
            IconKey = "gamepad"
        };
        var catBroadcast = new Category
        {
            Name = "Yayın & Bildirim",
            Description = "Canlı yayın uyarıları, telsiz ve dramatik anons efektleri.",
            ColorHex = "#F59E0B",
            IconKey = "broadcast"
        };
        var catMusic = new Category
        {
            Name = "Müzik & Giriş",
            Description = "Yayın girişleri ve arka plan stüdyo akorları.",
            ColorHex = "#EC4899",
            IconKey = "music"
        };

        await db.Categories.AddRangeAsync(
            new[] { catReactions, catGaming, catBroadcast, catMusic },
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // 2. Seed 9 AudioTracks pointing to the generated WAV files
        AudioTrack CreateTrack(string title, string fileName, Category category, string tags, int playCount, float defaultVolume = 0.9f)
        {
            var info = samples[fileName];
            return new AudioTrack
            {
                Title = title,
                FilePath = info.FullPath,
                DurationSeconds = info.DurationSeconds,
                FileSizeKb = info.FileSizeKb,
                Format = "WAV",
                CategoryId = category.Id,
                Tags = tags,
                PlayCount = playCount,
                DefaultVolume = defaultVolume
            };
        }

        var tracks = new List<AudioTrack>
        {
            CreateTrack("Zafer Fanfarı", "victory_fanfare.wav", catReactions, "#zafer,#victory,#fanfare,#alkis", 24, 0.95f),
            CreateTrack("Alkış Çanı", "applause_chime.wav", catReactions, "#alkis,#applause,#kutlama,#chime", 18, 0.90f),
            CreateTrack("Retro Lazer", "retro_laser.wav", catGaming, "#lazer,#laser,#scifi,#oyun", 15, 0.85f),
            CreateTrack("Dramatik Korna", "dramatic_horn.wav", catBroadcast, "#dramatik,#horn,#epic,#yayin", 21, 0.92f),
            CreateTrack("Komedi Rimshot", "comedy_rimshot.wav", catReactions, "#komedi,#rimshot,#espri,#badumtss", 19, 0.90f),
            CreateTrack("Yayın Bildirimi", "stream_alert.wav", catBroadcast, "#bildirim,#alert,#stream,#yayin", 14, 0.88f),
            CreateTrack("Telsiz Anlaşıldı", "radio_roger.wav", catBroadcast, "#telsiz,#roger,#radio,#beep", 9, 0.85f),
            CreateTrack("Oyun Güçlendirme", "game_powerup.wav", catGaming, "#powerup,#8bit,#levelup,#oyun", 12, 0.88f),
            CreateTrack("Stüdyo Giriş Pedi", "studio_intro_pad.wav", catMusic, "#intro,#pad,#muzik,#rhodes", 6, 0.80f)
        };

        await db.AudioTracks.AddRangeAsync(tracks, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // 3. Seed 12 SoundboardSlots (F1..F12)
        // Slots 1..3 have MobileFavoriteRank 1..3 (Triangle, Square, Star).
        // Slots 1..9 pre-assigned to tracks 0..8; slots 10..12 unassigned for Drag & Drop demos.
        var slots = new List<SoundboardSlot>(12);
        for (int slotNum = 1; slotNum <= 12; slotNum++)
        {
            var assignedTrack = slotNum <= tracks.Count ? tracks[slotNum - 1] : null;
            var slot = new SoundboardSlot
            {
                SlotNumber = slotNum,
                HotkeyChord = $"F{slotNum}",
                AudioTrackId = assignedTrack?.Id,
                Volume = assignedTrack?.DefaultVolume ?? 1.0f,
                TriggersDucking = slotNum is 1 or 4 or 6,
                Loop = false,
                MobileFavoriteRank = slotNum <= 3 ? slotNum : null
            };
            slots.Add(slot);
        }

        await db.SoundboardSlots.AddRangeAsync(slots, cancellationToken);

        // 4. Seed 4 VoicePresets
        var presets = new[]
        {
            new VoicePreset
            {
                PresetName = "Doğal Stüdyo",
                Description = "Temiz, dengeli ve doğal yayın mikrofonu profili.",
                PitchShiftSemitones = 0.0f,
                GateThresholdDb = -48.0f,
                EqLowGainDb = 1.0f,
                EqMidGainDb = 0.5f,
                EqHighGainDb = 1.5f,
                LimiterThresholdDb = -1.5f,
                IsAiGenerated = false
            },
            new VoicePreset
            {
                PresetName = "Radyo Spikeri",
                Description = "Derin bas ve parlak tizlerle güçlü radyo yayıncısı tonu.",
                PitchShiftSemitones = -1.0f,
                GateThresholdDb = -42.0f,
                EqLowGainDb = 5.5f,
                EqMidGainDb = -1.5f,
                EqHighGainDb = 3.5f,
                LimiterThresholdDb = -1.0f,
                IsAiGenerated = false
            },
            new VoicePreset
            {
                PresetName = "Askeri Telsiz",
                Description = "Dar bantlı orta frekans vurgulu telsiz iletişim efekti.",
                PitchShiftSemitones = 0.0f,
                GateThresholdDb = -36.0f,
                EqLowGainDb = -12.0f,
                EqMidGainDb = 8.0f,
                EqHighGainDb = -9.0f,
                LimiterThresholdDb = -3.0f,
                IsAiGenerated = false
            },
            new VoicePreset
            {
                PresetName = "Sıcak Podcast",
                Description = "Uzun konuşmalar için yormayan sıcak ve dolgun podcast profili.",
                PitchShiftSemitones = 0.0f,
                GateThresholdDb = -50.0f,
                EqLowGainDb = 3.5f,
                EqMidGainDb = 1.0f,
                EqHighGainDb = 2.0f,
                LimiterThresholdDb = -2.0f,
                IsAiGenerated = false
            }
        };

        await db.VoicePresets.AddRangeAsync(presets, cancellationToken);

        // 5. Seed 6 starter ActivityLogs
        var now = DateTime.UtcNow;
        var logs = new[]
        {
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-45),
                ActionType = ActivityActionType.System,
                Description = "MicBridge Studio veritabanı ve başlangıç ses kütüphanesi oluşturuldu.",
                Details = "9 başlangıç WAV dosyası ve 12 soundboard slotu hazırlandı."
            },
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-32),
                ActionType = ActivityActionType.PresetApplied,
                Description = "Radyo Spikeri ses profili aktif edildi.",
                Details = "EQ: +5.5 / -1.5 / +3.5 dB, Gate: -42 dB"
            },
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-24),
                ActionType = ActivityActionType.Play,
                Description = "Zafer Fanfarı (Slot 1 / F1) çalındı.",
                RelatedEntityId = tracks[0].Id
            },
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-18),
                ActionType = ActivityActionType.Play,
                Description = "Dramatik Korna (Slot 4 / F4) çalındı.",
                RelatedEntityId = tracks[3].Id
            },
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-11),
                ActionType = ActivityActionType.SlotAssigned,
                Description = "Slot 1..3 mobil hızlı favorilere (Üçgen, Kare, Yıldız) bağlandı.",
                Details = "Android Companion favori senkronizasyonu için hazır."
            },
            new ActivityLog
            {
                Timestamp = now.AddMinutes(-4),
                ActionType = ActivityActionType.AiPrompt,
                Description = "Gemini AI ses asistanı bağlantısı doğrulandı.",
                Details = "Akıllı preset üretimi ve doğal dil ses araması kullanıma hazır."
            }
        };

        await db.ActivityLogs.AddRangeAsync(logs, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
