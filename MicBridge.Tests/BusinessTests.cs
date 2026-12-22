using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Business;
using MicBridge.Business.AI;
using MicBridge.Business.Audio;
using MicBridge.Business.Services;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NAudio.Wave;
using Xunit;

namespace MicBridge.Tests;

public class BusinessTests
{
    [Fact]
    public async Task CategoryService_Rejects_DuplicateName_And_DeleteWithTracks()
    {
        using var uow = new InMemoryUnitOfWork();
        var service = new CategoryService(uow);

        var created = await service.CreateAsync(new Category { Name = "Tepkiler", ColorHex = "#10B981" });
        Assert.True(created.Id > 0);

        await Assert.ThrowsAsync<EntityValidationException>(() =>
            service.CreateAsync(new Category { Name = "tepkiler", ColorHex = "#3B82F6" }));

        await uow.AudioTracks.AddAsync(new AudioTrack
        {
            Title = "Alkış",
            FilePath = "alkis.wav",
            CategoryId = created.Id
        });
        await uow.SaveChangesAsync();

        await Assert.ThrowsAsync<EntityValidationException>(() => service.DeleteAsync(created.Id));

        var emptyCat = await service.CreateAsync(new Category { Name = "Boş Kategori", ColorHex = "#F59E0B" });
        await service.DeleteAsync(emptyCat.Id);
        Assert.Null(await service.GetByIdAsync(emptyCat.Id));
    }

    [Fact]
    public async Task AudioTrackService_ValidatesFile_Searches_And_ComputesStatistics()
    {
        using var uow = new InMemoryUnitOfWork();
        var categoryService = new CategoryService(uow);
        var trackService = new AudioTrackService(uow);

        var catEffects = await categoryService.CreateAsync(new Category { Name = "Efektler", ColorHex = "#10B981" });
        var catMusic = await categoryService.CreateAsync(new Category { Name = "Müzik", ColorHex = "#6366F1" });

        // Missing file throws AudioFileNotFoundException when validateFileExists = true
        await Assert.ThrowsAsync<AudioFileNotFoundException>(() =>
            trackService.CreateAsync(new AudioTrack
            {
                Title = "Olmayan Ses",
                FilePath = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid():N}.wav"),
                CategoryId = catEffects.Id
            }, validateFileExists: true));

        // Create with validateFileExists = false
        var t1 = await trackService.CreateAsync(new AudioTrack
        {
            Title = "Airhorn Patlaması",
            FilePath = "airhorn.wav",
            CategoryId = catEffects.Id,
            Tags = "uyarı, yüksek, yayın",
            DurationSeconds = 2.5,
            FileSizeKb = 120,
            PlayCount = 15
        }, validateFileExists: false);

        var t2 = await trackService.CreateAsync(new AudioTrack
        {
            Title = "Lo-Fi Intro",
            FilePath = "lofi.mp3",
            CategoryId = catMusic.Id,
            Tags = "müzik, sakin, arka-plan",
            DurationSeconds = 30.0,
            FileSizeKb = 850,
            PlayCount = 4
        }, validateFileExists: false);

        await uow.SoundboardSlots.AddAsync(new SoundboardSlot
        {
            SlotNumber = 1,
            AudioTrackId = t1.Id,
            HotkeyChord = "F1"
        });
        await uow.VoicePresets.AddAsync(new VoicePreset
        {
            PresetName = "AI Radyo",
            IsAiGenerated = true
        });
        await uow.SaveChangesAsync();

        var searchByTag = await trackService.SearchAsync("sakin");
        Assert.Single(searchByTag);
        Assert.Equal(t2.Id, searchByTag[0].Id);

        var searchByCategory = await trackService.SearchAsync("efekt");
        Assert.Single(searchByCategory);
        Assert.Equal(t1.Id, searchByCategory[0].Id);

        var stats = await trackService.GetStatisticsAsync(topCount: 5);
        Assert.Equal(2, stats.TotalTracks);
        Assert.Equal(2, stats.TotalCategories);
        Assert.Equal(1, stats.AssignedSlots);
        Assert.Equal(1, stats.TotalVoicePresets);
        Assert.Equal(1, stats.AiGeneratedPresets);
        Assert.Equal(19, stats.TotalPlayCount);
        Assert.Equal(32.5, stats.TotalLibraryDurationSeconds, 2);
        Assert.Equal(2, stats.TopTracks.Count);
        Assert.Equal(t1.Title, stats.TopTracks[0].Title);
        Assert.Equal(2, stats.CategoryBreakdown.Count);
        Assert.Equal("Efektler", stats.CategoryBreakdown[0].CategoryName);
        Assert.Equal(15, stats.CategoryBreakdown[0].TotalPlays);
    }

    [Fact]
    public async Task SoundboardService_Assign_OverwriteGuard_Trigger_IncrementsPlayCount_And_Logs()
    {
        using var uow = new InMemoryUnitOfWork();
        var fakeEngine = new FakeAudioEngineService();
        var soundboardService = new SoundboardService(uow, fakeEngine);

        var tempFile = Path.Combine(Path.GetTempPath(), $"micbridge_test_{Guid.NewGuid():N}.wav");
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0x52, 0x49, 0x46, 0x46 });

        try
        {
            var cat = new Category { Name = "Genel", ColorHex = "#10B981" };
            await uow.Categories.AddAsync(cat);
            await uow.SaveChangesAsync();

            var track1 = new AudioTrack { Title = "Zafer", FilePath = tempFile, CategoryId = cat.Id };
            var track2 = new AudioTrack { Title = "Alkış", FilePath = tempFile, CategoryId = cat.Id };
            await uow.AudioTracks.AddAsync(track1);
            await uow.AudioTracks.AddAsync(track2);
            await uow.SaveChangesAsync();

            // Invalid slot numbers throw EntityValidationException
            await Assert.ThrowsAsync<EntityValidationException>(() =>
                soundboardService.AssignTrackAsync(0, track1.Id));
            await Assert.ThrowsAsync<EntityValidationException>(() =>
                soundboardService.AssignTrackAsync(13, track1.Id));

            // Assign slot 1
            var slot1 = await soundboardService.AssignTrackAsync(1, track1.Id, overwrite: false, customLabel: "GG!");
            Assert.Equal(track1.Id, slot1.AudioTrackId);
            Assert.Equal("GG!", slot1.CustomLabel);

            // Second assignment with overwrite=false throws SlotAlreadyAssignedException
            var ex = await Assert.ThrowsAsync<SlotAlreadyAssignedException>(() =>
                soundboardService.AssignTrackAsync(1, track2.Id, overwrite: false));
            Assert.Equal(1, ex.SlotNumber);
            Assert.Equal(track1.Id, ex.ExistingAudioTrackId);

            // Update settings
            slot1.Volume = 0.75f;
            slot1.TriggersDucking = true;
            slot1.Loop = true;
            var updated = await soundboardService.UpdateSlotSettingsAsync(slot1);
            Assert.True(updated.TriggersDucking);
            Assert.Equal(0.75f, updated.Volume, 3);

            // Trigger slot -> plays on engine, increments PlayCount, logs ActivityActionType.Play
            var triggered = await soundboardService.TriggerSlotAsync(1);
            Assert.Single(fakeEngine.PlayedSlotNumbers);
            Assert.Equal(1, fakeEngine.PlayedSlotNumbers[0]);
            Assert.Equal(1, triggered.AudioTrack!.PlayCount);

            var logs = await uow.ActivityLogs.GetAllAsync();
            Assert.Contains(logs, l => l.ActionType == ActivityActionType.Play && l.RelatedEntityId == track1.Id);

            // Stop & Clear
            await soundboardService.StopSlotAsync(1);
            Assert.Contains(1, fakeEngine.StoppedSlotNumbers);

            var cleared = await soundboardService.ClearSlotAsync(1);
            Assert.False(cleared.IsAssigned);

            await soundboardService.StopAllAsync();
            Assert.Equal(1, fakeEngine.StopAllCalls);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public async Task VoicePresetService_AppliesPresetToEngine_And_LogsActivity()
    {
        using var uow = new InMemoryUnitOfWork();
        var fakeEngine = new FakeAudioEngineService();
        var presetService = new VoicePresetService(uow, fakeEngine);

        var preset = await presetService.CreateAsync(new VoicePreset
        {
            PresetName = "Podcast Sıcak",
            Description = "Sıcak yayın tonu",
            EqLowGainDb = 3.5f,
            EqMidGainDb = 1.0f,
            EqHighGainDb = 2.5f,
            GateThresholdDb = -46.0f,
            LimiterThresholdDb = -1.5f
        });

        var applied = await presetService.ApplyPresetAsync(preset.Id);
        Assert.Equal(preset.Id, applied.Id);
        Assert.NotNull(fakeEngine.ActivePreset);
        Assert.Equal("Podcast Sıcak", fakeEngine.ActivePreset!.PresetName);

        var logs = await uow.ActivityLogs.GetAllAsync();
        Assert.Contains(logs, l => l.ActionType == ActivityActionType.PresetApplied && l.RelatedEntityId == preset.Id);
    }

    [Fact]
    public async Task ActivityLogService_Logs_QueriesRecent_And_ClearsOlder()
    {
        using var uow = new InMemoryUnitOfWork();
        var logService = new ActivityLogService(uow);

        var oldLog = await logService.LogAsync(ActivityActionType.System, "Eski kayıt");
        oldLog.Timestamp = DateTime.UtcNow.AddDays(-10);
        uow.ActivityLogs.Update(oldLog);
        await uow.SaveChangesAsync();

        await logService.LogAsync(ActivityActionType.Play, "Yeni kayıt 1");
        await logService.LogAsync(ActivityActionType.Stop, "Yeni kayıt 2");

        var recent = await logService.GetRecentAsync(2);
        Assert.Equal(2, recent.Count);

        await logService.ClearOlderThanAsync(DateTime.UtcNow.AddDays(-1));
        var remaining = await logService.GetRecentAsync(10);
        Assert.Equal(2, remaining.Count);
        Assert.DoesNotContain(remaining, l => l.Description == "Eski kayıt");
    }

    [Fact]
    public void StudioDspSampleProvider_Bypass_SkipsGateAndEq_While_KeepingDuckingAndLimiterActive()
    {
        var format = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);

        // 1. Verify Noise Gate attenuates quiet signal when AreEffectsEnabled = true,
        //    but passes signal through when AreEffectsEnabled = false.
        var quietSource = new ConstantSampleProvider(format, 0.01f); // ~ -40 dBFS
        var dspGate = new StudioDspSampleProvider(quietSource)
        {
            AreEffectsEnabled = true,
            GateThresholdDb = -12.0f, // threshold ~0.251, much higher than 0.01
            MicGain = 1.0f,
            LimiterThresholdDb = 0.0f
        };

        var buf = new float[48000]; // 0.5 seconds stereo so gate release settles
        dspGate.Read(buf, 0, buf.Length);
        var tailWithGate = MathF.Abs(buf[^1]);
        Assert.True(tailWithGate < 0.002f, $"Expected gate to attenuate quiet signal, got {tailWithGate}");

        dspGate.AreEffectsEnabled = false;
        dspGate.Read(buf, 0, buf.Length);
        var tailBypassed = MathF.Abs(buf[^1]);
        Assert.InRange(tailBypassed, 0.009f, 0.011f);

        // 2. Verify Ducking STILL attenuates when AreEffectsEnabled = false!
        var steadySource = new ConstantSampleProvider(format, 0.5f);
        var dspDuck = new StudioDspSampleProvider(steadySource)
        {
            AreEffectsEnabled = false,
            MicGain = 1.0f,
            DuckingAmount = 0.60f, // target gain = 0.40 => 0.5 * 0.4 = 0.20
            IsDuckingTriggered = true,
            LimiterThresholdDb = 0.0f
        };

        dspDuck.Read(buf, 0, buf.Length);
        var duckedTail = buf[^1];
        Assert.True(dspDuck.IsDuckingActive);
        Assert.InRange(duckedTail, 0.19f, 0.21f);

        // 3. Verify Soft Master Limiter STILL caps signal when AreEffectsEnabled = false!
        var hotSource = new ConstantSampleProvider(format, 1.5f);
        var dspLimiter = new StudioDspSampleProvider(hotSource)
        {
            AreEffectsEnabled = false,
            MicGain = 1.5f,
            LimiterThresholdDb = -6.0f // ~0.501 linear ceiling
        };

        dspLimiter.Read(buf, 0, 2048);
        var maxOutput = buf.Take(2048).Max(MathF.Abs);
        Assert.True(maxOutput <= 0.505f, $"Expected limiter to cap below ~0.501, got {maxOutput}");
    }

    [Fact]
    public void MeteringSampleProvider_ComputesPeakRmsAndClipping()
    {
        var format = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
        var source = new ConstantSampleProvider(format, 0.5f);
        var meter = new MeteringSampleProvider(source);

        var buf = new float[1024];
        meter.Read(buf, 0, buf.Length);

        Assert.InRange(meter.Peak, 0.49f, 0.51f);
        Assert.InRange(meter.Rms, 0.49f, 0.51f);
        Assert.False(meter.IsClipping);

        var clippingMeter = new MeteringSampleProvider(new ConstantSampleProvider(format, 1.0f));
        clippingMeter.Read(buf, 0, buf.Length);
        Assert.True(clippingMeter.IsClipping);
    }

    [Fact]
    public async Task GeminiAiService_Throws_AiServiceUnavailableException_When_KeyMissing_Or_Placeholder()
    {
        var originalEnv = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Gemini:ApiKey"] = "YOUR_GEMINI_API_KEY_HERE"
                })
                .Build();

            using var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)));

            var ai = new GeminiAiService(config, httpClient);
            Assert.False(ai.IsApiKeyConfigured);

            await Assert.ThrowsAsync<AiServiceUnavailableException>(() =>
                ai.GenerateVoicePresetAsync("Radyo yayıncısı sesi"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalEnv);
        }
    }

    [Fact]
    public async Task GeminiAiService_Parses_FencedJson_ClampsPresetBounds_And_ParsesTagsAndSearch()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-live-key-12345",
                ["Gemini:Model"] = "gemini-2.5-flash"
            })
            .Build();

        // 1. Preset generation with markdown code fence & out-of-range values that must be clamped
        var fencedPresetJson = """
            ```json
            {
              "presetName": "Siber Radyo",
              "description": "Metalik telsiz yayını",
              "pitchShiftSemitones": 25.0,
              "gateThresholdDb": -120.0,
              "eqLowGainDb": -30.0,
              "eqMidGainDb": 8.5,
              "eqHighGainDb": 22.0,
              "limiterThresholdDb": -50.0
            }
            ```
            """;

        using var presetClient = new HttpClient(new StubHttpMessageHandler(_ => BuildGeminiEnvelopeResponse(fencedPresetJson)));
        var presetAi = new GeminiAiService(config, presetClient);
        Assert.True(presetAi.IsApiKeyConfigured);

        var presetDto = await presetAi.GenerateVoicePresetAsync("Siber radyo sesi");
        Assert.Equal("Siber Radyo", presetDto.PresetName);
        Assert.Equal(12.0f, presetDto.PitchShiftSemitones);
        Assert.Equal(-90.0f, presetDto.GateThresholdDb);
        Assert.Equal(-18.0f, presetDto.EqLowGainDb);
        Assert.Equal(8.5f, presetDto.EqMidGainDb);
        Assert.Equal(18.0f, presetDto.EqHighGainDb);
        Assert.Equal(-24.0f, presetDto.LimiterThresholdDb);

        var entity = presetDto.ToEntity();
        Assert.True(entity.IsAiGenerated);

        // 2. Smart tagging
        var tagJson = """{"suggestedCategory":"Tepki","tags":["alkış","tebrik","yayın"],"rationale":"Alkış efekti."}""";
        using var tagClient = new HttpClient(new StubHttpMessageHandler(_ => BuildGeminiEnvelopeResponse(tagJson)));
        var tagAi = new GeminiAiService(config, tagClient);

        var tags = await tagAi.SuggestTagsAsync("alkis_efekti.wav", new[] { "Tepki", "Müzik" });
        Assert.Equal("Tepki", tags.SuggestedCategory);
        Assert.Equal(3, tags.Tags.Count);

        // 3. Semantic search
        var catalog = new List<AudioTrack>
        {
            new() { Id = 10, Title = "Zafer Alkışı", FilePath = "a.wav", Tags = "alkış, kutlama" },
            new() { Id = 11, Title = "Üzgün Trombon", FilePath = "b.wav", Tags = "fail, komedi" }
        };

        var searchJson = """{"results":[{"audioTrackId":11,"confidenceScore":0.94,"matchReason":"Kaybetme anı için ideal"}]}""";
        using var searchClient = new HttpClient(new StubHttpMessageHandler(_ => BuildGeminiEnvelopeResponse(searchJson)));
        var searchAi = new GeminiAiService(config, searchClient);

        var matches = await searchAi.SearchSoundSemanticAsync("kaybedince çalınacak komik ses", catalog);
        Assert.Single(matches);
        Assert.Equal(11, matches[0].AudioTrackId);
        Assert.Equal("Üzgün Trombon", matches[0].TrackTitle);
        Assert.Equal(0.94, matches[0].ConfidenceScore);

        // 4. Non-2xx status throws AiServiceUnavailableException with status code
        using var errorClient = new HttpClient(new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("""{"error":"quota exceeded"}""", Encoding.UTF8, "application/json")
            }));
        var errorAi = new GeminiAiService(config, errorClient);

        var apiEx = await Assert.ThrowsAsync<AiServiceUnavailableException>(() =>
            errorAi.GenerateVoicePresetAsync("test"));
        Assert.Equal(429, apiEx.StatusCode);
    }

    [Fact]
    public async Task GeminiAiService_DefaultsToNeonLow_And_SkipsThoughtParts()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-live-key-neon"
            })
            .Build();

        Uri? capturedUri = null;
        string? capturedRequestJson = null;

        var responseEnvelope = """
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      { "thought": true, "text": "Let me design a warm radio EQ curve..." },
                      { "text": "{\"presetName\":\"Gece Radyosu\",\"description\":\"Sıcak yayın tonu\",\"pitchShiftSemitones\":-1.0,\"gateThresholdDb\":-42.0,\"eqLowGainDb\":3.5,\"eqMidGainDb\":1.5,\"eqHighGainDb\":-2.0,\"limiterThresholdDb\":-3.0}" }
                    ]
                  }
                }
              ]
            }
            """;

        using var client = new HttpClient(new StubHttpMessageHandler(req =>
        {
            capturedUri = req.RequestUri;
            capturedRequestJson = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseEnvelope, Encoding.UTF8, "application/json")
            };
        }));

        var ai = new GeminiAiService(config, client);
        var preset = await ai.GenerateVoicePresetAsync("Gece radyo spikeri");

        Assert.NotNull(capturedUri);
        Assert.Contains("/gemini-4-helium:generateContent", capturedUri!.AbsoluteUri);
        Assert.NotNull(capturedRequestJson);
        using var reqDoc = System.Text.Json.JsonDocument.Parse(capturedRequestJson!);
        var thinkingLevel = reqDoc.RootElement
            .GetProperty("generationConfig")
            .GetProperty("thinkingConfig")
            .GetProperty("thinkingLevel")
            .GetString();
        Assert.Equal("LOW", thinkingLevel);

        Assert.Equal("Gece Radyosu", preset.PresetName);
        Assert.Equal(-1.0f, preset.PitchShiftSemitones);
        Assert.Equal(3.5f, preset.EqLowGainDb);
    }

    [Fact]
    public async Task GeminiAiService_FallsBack_ToSecondaryModel_OnHttp503()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-live-key-fallback"
            })
            .Build();

        var attemptedUris = new List<string>();
        var okJson = """{"presetName":"Yedek Model Preseti","description":"503 sonrası yedek model","pitchShiftSemitones":0.0,"gateThresholdDb":-45.0,"eqLowGainDb":2.0,"eqMidGainDb":0.0,"eqHighGainDb":1.5,"limiterThresholdDb":-1.0}""";

        using var client = new HttpClient(new StubHttpMessageHandler(req =>
        {
            var uri = req.RequestUri!.AbsoluteUri;
            attemptedUris.Add(uri);
            if (uri.Contains("/gemini-4-helium:generateContent", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("""{"error":{"code":503,"message":"high demand"}}""", Encoding.UTF8, "application/json")
                };
            }

            return BuildGeminiEnvelopeResponse(okJson);
        }));

        var ai = new GeminiAiService(config, client);
        var preset = await ai.GenerateVoicePresetAsync("Yayın sesi");

        Assert.Equal(2, attemptedUris.Count);
        Assert.Contains("/gemini-4-helium:generateContent", attemptedUris[0]);
        Assert.Contains("/gemini-4-hydrogen:generateContent", attemptedUris[1]);
        Assert.Equal("Yedek Model Preseti", preset.PresetName);
    }

    [Fact]
    public async Task GeminiAiService_GenerateVoiceClipAsync_WritesDirectWavResponse_And_ReturnsMetadata()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-live-key-tts-wav"
            })
            .Build();

        // Build a valid 0.5-second 24kHz 16-bit mono WAV in memory
        byte[] wavPayload;
        using (var ms = new MemoryStream())
        {
            using (var writer = new WaveFileWriter(ms, new WaveFormat(24000, 16, 1)))
            {
                var samples = new byte[24000]; // 0.5s * 24000 Hz * 2 bytes = 24000 bytes
                writer.Write(samples, 0, samples.Length);
            }

            wavPayload = ms.ToArray();
        }

        Uri? capturedUri = null;
        string? capturedRequestJson = null;

        using var client = new HttpClient(new StubHttpMessageHandler(req =>
        {
            capturedUri = req.RequestUri;
            capturedRequestJson = req.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            return BuildGeminiAudioEnvelopeResponse(wavPayload, "audio/wav");
        }));

        var tempDir = Path.Combine(Path.GetTempPath(), $"micbridge_tts_test_{Guid.NewGuid():N}");
        try
        {
            var ai = new GeminiAiService(config, client);
            var result = await ai.GenerateVoiceClipAsync(
                "Heyecanlı spiker gibi: Yayın başlıyor, hoş geldiniz!",
                "Puck",
                tempDir);

            Assert.NotNull(capturedUri);
            Assert.Contains("/gemini-3.8-flash-tts:generateContent", capturedUri!.AbsoluteUri);
            Assert.NotNull(capturedRequestJson);
            using var reqDoc = System.Text.Json.JsonDocument.Parse(capturedRequestJson!);
            var modalities = reqDoc.RootElement.GetProperty("generationConfig").GetProperty("responseModalities");
            Assert.Equal("AUDIO", modalities[0].GetString());
            var voiceName = reqDoc.RootElement
                .GetProperty("generationConfig")
                .GetProperty("speechConfig")
                .GetProperty("voiceConfig")
                .GetProperty("prebuiltVoiceConfig")
                .GetProperty("voiceName")
                .GetString();
            Assert.Equal("Puck", voiceName);

            Assert.True(File.Exists(result.FilePath));
            var savedBytes = await File.ReadAllBytesAsync(result.FilePath);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(savedBytes, 0, 4));
            Assert.Equal("WAVE", Encoding.ASCII.GetString(savedBytes, 8, 4));
            Assert.Equal("gemini-3.8-flash-tts", result.ModelUsed);
            Assert.Equal("Puck", result.VoiceName);
            Assert.InRange(result.DurationSeconds, 0.45, 0.55);
            Assert.True(result.FileSizeKb > 0);
            Assert.False(string.IsNullOrWhiteSpace(result.Title));
            Assert.True(result.Title.Length <= 50);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task GeminiAiService_GenerateVoiceClipAsync_FallsBackOn503_And_WrapsRawPcmAsWav()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = "test-live-key-tts-fallback"
            })
            .Build();

        // 1.0 second of 24kHz 16-bit mono raw PCM (48000 bytes, no RIFF header)
        var rawPcm = new byte[48000];
        var attemptedUris = new List<string>();

        using var client = new HttpClient(new StubHttpMessageHandler(req =>
        {
            var uri = req.RequestUri!.AbsoluteUri;
            attemptedUris.Add(uri);

            if (uri.Contains("/gemini-3.8-flash-tts:generateContent", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("""{"error":{"code":503,"message":"overloaded"}}""", Encoding.UTF8, "application/json")
                };
            }

            return BuildGeminiAudioEnvelopeResponse(rawPcm, "audio/L16;codec=pcm;rate=24000");
        }));

        var tempDir = Path.Combine(Path.GetTempPath(), $"micbridge_tts_pcm_{Guid.NewGuid():N}");
        try
        {
            var ai = new GeminiAiService(config, client);
            var result = await ai.GenerateVoiceClipAsync(
                "Dramatik tonla: Hazır mısınız? Başlıyoruz.",
                "Charon",
                tempDir);

            Assert.Equal(2, attemptedUris.Count);
            Assert.Contains("/gemini-3.8-flash-tts:generateContent", attemptedUris[0]);
            Assert.Contains("/gemini-3.8-flash-lite-tts:generateContent", attemptedUris[1]);

            Assert.Equal("gemini-3.8-flash-lite-tts", result.ModelUsed);
            Assert.Equal("Charon", result.VoiceName);
            Assert.True(File.Exists(result.FilePath));

            var savedBytes = await File.ReadAllBytesAsync(result.FilePath);
            Assert.Equal(44 + rawPcm.Length, savedBytes.Length);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(savedBytes, 0, 4));
            Assert.Equal("WAVE", Encoding.ASCII.GetString(savedBytes, 8, 4));

            using var reader = new WaveFileReader(result.FilePath);
            Assert.Equal(24000, reader.WaveFormat.SampleRate);
            Assert.Equal(1, reader.WaveFormat.Channels);
            Assert.Equal(16, reader.WaveFormat.BitsPerSample);
            Assert.InRange(reader.TotalTime.TotalSeconds, 0.95, 1.05);
            Assert.InRange(result.DurationSeconds, 0.95, 1.05);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void GeminiAiFallback_ProvidesOfflineDemoPreset_Tags_And_SemanticSearch()
    {
        var radioPreset = GeminiAiFallback.GenerateOfflineDemoPreset("Eski radyo yayıncısı tonu");
        Assert.Contains("Radyo", radioPreset.PresetName, StringComparison.OrdinalIgnoreCase);
        var entity = radioPreset.ToEntity();
        Assert.True(entity.IsAiGenerated);

        var tagSuggestion = GeminiAiFallback.SuggestOfflineTags("victory_applause_clip.wav", new[] { "Tepki", "Müzik" });
        Assert.Equal("Tepki", tagSuggestion.SuggestedCategory);
        Assert.NotEmpty(tagSuggestion.Tags);

        var tracks = new List<AudioTrack>
        {
            new() { Id = 1, Title = "Kahkaha Efekti", FilePath = "a.wav", Tags = "komedi, gülme" },
            new() { Id = 2, Title = "Siren Alarmı", FilePath = "b.wav", Tags = "uyarı, bildirim" }
        };

        var searchResults = GeminiAiFallback.SearchOfflineSemantic("komik meme sesi", tracks);
        Assert.NotEmpty(searchResults);
        Assert.Equal(1, searchResults[0].AudioTrackId);
    }

    [Fact]
    public void DependencyInjection_RegistersAllBusinessServices()
    {
        var services = new ServiceCollection();
        IConfiguration config = new ConfigurationBuilder().Build();
        services.AddSingleton(config);
        services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
        services.AddMicBridgeBusiness();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICategoryService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAudioTrackService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISoundboardService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IVoicePresetService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IActivityLogService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAudioEngineService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAiAssistantService>());
    }

    private static HttpResponseMessage BuildGeminiEnvelopeResponse(string modelText)
    {
        var escaped = System.Text.Json.JsonSerializer.Serialize(modelText);
        var envelope = $$"""
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      { "text": {{escaped}} }
                    ]
                  }
                }
              ]
            }
            """;

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(envelope, Encoding.UTF8, "application/json")
        };
    }

    private static HttpResponseMessage BuildGeminiAudioEnvelopeResponse(byte[] audioBytes, string mimeType)
    {
        var base64 = Convert.ToBase64String(audioBytes);
        var escapedMime = System.Text.Json.JsonSerializer.Serialize(mimeType);
        var envelope = $$"""
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      {
                        "inlineData": {
                          "mimeType": {{escapedMime}},
                          "data": "{{base64}}"
                        }
                      }
                    ]
                  }
                }
              ]
            }
            """;

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(envelope, Encoding.UTF8, "application/json")
        };
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }

    private sealed class ConstantSampleProvider : ISampleProvider
    {
        private readonly float _value;

        public ConstantSampleProvider(WaveFormat format, float value)
        {
            WaveFormat = format;
            _value = value;
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            for (var i = 0; i < count; i++)
            {
                buffer[offset + i] = _value;
            }

            return count;
        }
    }

    private sealed class FakeAudioEngineService : IAudioEngineService
    {
        public List<int> PlayedSlotNumbers { get; } = new();
        public List<int> StoppedSlotNumbers { get; } = new();
        public int StopAllCalls { get; private set; }

        public IReadOnlyList<AudioDeviceDto> GetInputDevices() => Array.Empty<AudioDeviceDto>();
        public IReadOnlyList<AudioDeviceDto> GetOutputDevices() => Array.Empty<AudioDeviceDto>();
        public AudioDeviceDto? SelectedInputDevice => null;
        public AudioDeviceDto? SelectedOutputDevice => null;
        public void SelectInputDevice(string deviceId) { }
        public void SelectOutputDevice(string deviceId) { }

        public Task PlaySlotAsync(SoundboardSlot slot, CancellationToken cancellationToken = default)
        {
            PlayedSlotNumbers.Add(slot.SlotNumber);
            return Task.CompletedTask;
        }

        public Task PlaySlotAsync(int slotNumber, string filePath, float volume = 1, bool loop = false, bool triggersDucking = false, CancellationToken cancellationToken = default)
        {
            PlayedSlotNumbers.Add(slotNumber);
            return Task.CompletedTask;
        }

        public void StopSlot(int slotNumber) => StoppedSlotNumbers.Add(slotNumber);
        public void StopAll() => StopAllCalls++;
        public Task PreviewFileAsync(string filePath, float volume = 1, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void StopPreview() { }
        public bool IsSlotPlaying(int slotNumber) => PlayedSlotNumbers.Contains(slotNumber) && !StoppedSlotNumbers.Contains(slotNumber);
        public void SetSlotVolume(int slotNumber, float volume) { }
        public float MasterVolume { get; set; } = 1f;
        public float MicGain { get; set; } = 1f;
        public bool IsMicMuted { get; set; }
        public bool AreEffectsEnabled { get; set; } = true;
        public float DuckingAmount { get; set; } = 0.6f;
        public bool IsVirtualCableActive => false;
        public bool IsMonitoring => false;
        public VoicePreset? ActivePreset { get; private set; }
        public void ApplyVoicePreset(VoicePreset preset) => ActivePreset = preset;
        public void StartMonitoring() { }
        public void StopMonitoring() { }
        public event EventHandler<AudioMeterReadingDto>? MeterUpdated { add { } remove { } }
        public event EventHandler<SlotPlaybackStateDto>? SlotStateChanged { add { } remove { } }
        public event EventHandler<SlotPlaybackStateDto>? SlotProgressChanged { add { } remove { } }
        public void Dispose() { }
    }

    private sealed class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly List<T> _items = new();
        private int _nextId = 1;

        public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<T>>(_items.ToList());

        public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<T>>(_items.Where(predicate.Compile()).ToList());

        public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(predicate.Compile()));

        public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Any(predicate.Compile()));

        public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
            => Task.FromResult(predicate is null ? _items.Count : _items.Count(predicate.Compile()));

        public Task AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            if (entity.Id == 0)
            {
                entity.Id = _nextId++;
            }

            _items.Add(entity);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            foreach (var entity in entities)
            {
                if (entity.Id == 0)
                {
                    entity.Id = _nextId++;
                }

                _items.Add(entity);
            }

            return Task.CompletedTask;
        }

        public void Update(T entity)
        {
            var idx = _items.FindIndex(x => x.Id == entity.Id);
            if (idx >= 0)
            {
                _items[idx] = entity;
            }
        }

        public void Remove(T entity) => _items.RemoveAll(x => x.Id == entity.Id);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class InMemoryUnitOfWork : IUnitOfWork
    {
        private readonly Dictionary<Type, object> _repositories = new();

        public IRepository<Category> Categories => Repository<Category>();
        public IRepository<AudioTrack> AudioTracks => Repository<AudioTrack>();
        public IRepository<SoundboardSlot> SoundboardSlots => Repository<SoundboardSlot>();
        public IRepository<VoicePreset> VoicePresets => Repository<VoicePreset>();
        public IRepository<ActivityLog> ActivityLogs => Repository<ActivityLog>();

        public IRepository<T> Repository<T>() where T : BaseEntity
        {
            if (!_repositories.TryGetValue(typeof(T), out var repo))
            {
                repo = new InMemoryRepository<T>();
                _repositories[typeof(T)] = repo;
            }

            return (IRepository<T>)repo;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public void Dispose() { }
    }
}
