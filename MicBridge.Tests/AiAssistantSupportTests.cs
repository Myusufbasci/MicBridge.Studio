namespace MicBridge.Tests;

using MicBridge.Business.Audio;
using MicBridge.Business.Services;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using NAudio.Wave;
using Xunit;

/// <summary>AI asistanı sekmesinin yardımcı mantığı: preset adı benzersizliği, arama öğesi dönüşümü ve kütüphaneden anlık çalma.</summary>
public class AiAssistantSupportTests
{
    [Fact]
    public void MakeUnique_FreeName_ShouldReturnTrimmedName()
    {
        Assert.Equal("Robot", PresetNaming.MakeUnique("  Robot ", new[] { "Canavar" }));
    }

    [Fact]
    public void MakeUnique_TakenName_ShouldAppendNextFreeNumberIgnoringCase()
    {
        var existing = new[] { "Robot", "robot (2)" };
        Assert.Equal("ROBOT (3)", PresetNaming.MakeUnique("ROBOT", existing));
    }

    [Fact]
    public void MakeUnique_LongName_ShouldStayWithinFiftyCharacters()
    {
        var name = new string('a', 50);
        var result = PresetNaming.MakeUnique(name, new[] { name });
        Assert.Equal(50, result.Length);
        Assert.EndsWith(" (2)", result);
        // The result must be accepted by the entity rule that caps names at 50 characters.
        Assert.Equal(result, new VoicePreset { PresetName = result }.PresetName);
    }

    [Fact]
    public void SearchItem_From_ShouldCarryCategoryAndSortedTags()
    {
        var track = new AudioTrack("Lazer", "x.wav", 1, 1, AudioFormat.Wav, 1)
        {
            Id = 7,
            Category = new Category("Oyun Efektleri"),
            Tags = new List<Tag> { new("scifi"), new("laser") }
        };

        var item = AudioTrackSearchItem.From(track);

        Assert.Equal(7, item.Id);
        Assert.Equal("Oyun Efektleri", item.CategoryName);
        Assert.Equal(new[] { "laser", "scifi" }, item.Tags);
    }

    [Fact]
    public void PlayTrack_WithMissingFile_ShouldThrowAndNotPlay()
    {
        using var engine = new NAudioEngine(openDefaultOutput: false);
        var track = new AudioTrack("Eksik", Path.Combine(Path.GetTempPath(), $"yok_{Guid.NewGuid():N}.wav"), 1, 1, AudioFormat.Wav, 1) { Id = 9 };

        Assert.Throws<AudioFileNotFoundException>(() => engine.PlayTrack(track));
        Assert.False(engine.IsTrackPlaying(9));
    }

    [Fact]
    public void PlayTrack_SeveralAtOnce_StopOneOrAll_WithoutTouchingFavorites()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"micbridge_adhoc_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            using var engine = new NAudioEngine(openDefaultOutput: false);
            var first = new AudioTrack("Bir", WriteTone(folder, "bir.wav"), 1, 94, AudioFormat.Wav, 1) { Id = 1 };
            var second = new AudioTrack("İki", WriteTone(folder, "iki.wav"), 1, 94, AudioFormat.Wav, 1) { Id = 2 };

            engine.PlayTrack(first);
            engine.PlayTrack(second);
            Assert.True(engine.IsTrackPlaying(1));
            Assert.True(engine.IsTrackPlaying(2));
            for (int slot = 1; slot <= NAudioEngine.SlotCount; slot++)
                Assert.False(engine.IsSlotPlaying(slot));

            // Replaying the same track restarts it rather than layering a second copy.
            engine.PlayTrack(first);
            engine.StopTrack(1);
            Assert.False(engine.IsTrackPlaying(1));
            Assert.True(engine.IsTrackPlaying(2));

            engine.StopAll();
            Assert.False(engine.IsTrackPlaying(2));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void PlayTrack_BeyondVoiceLimit_ShouldReuseTheOldestVoice()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"micbridge_adhoc_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        try
        {
            using var engine = new NAudioEngine(openDefaultOutput: false);
            string path = WriteTone(folder, "ton.wav");
            for (int id = 1; id <= NAudioEngine.MaxTrackVoices + 1; id++)
                engine.PlayTrack(new AudioTrack("Ton", path, 1, 94, AudioFormat.Wav, 1) { Id = id });

            Assert.False(engine.IsTrackPlaying(1));
            Assert.True(engine.IsTrackPlaying(2));
            Assert.True(engine.IsTrackPlaying(NAudioEngine.MaxTrackVoices + 1));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string WriteTone(string folder, string name)
    {
        string path = Path.Combine(folder, name);
        using var writer = new WaveFileWriter(path, new WaveFormat(48000, 16, 1));
        writer.WriteSamples(Enumerable.Repeat(0.3f, 48000).ToArray(), 0, 48000);
        return path;
    }
}
