namespace MicBridge.Tests;

using MicBridge.Business.Audio;
using MicBridge.Business.Services;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using NAudio.Wave;
using Xunit;

/// <summary>AI asistanı sekmesinin yardımcı mantığı: preset adı benzersizliği, arama öğesi dönüşümü ve önizleme sesi.</summary>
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
    public void Preview_WithMissingFile_ShouldThrowAndNotPlay()
    {
        using var engine = new NAudioEngine(openDefaultOutput: false);
        var track = new AudioTrack("Eksik", Path.Combine(Path.GetTempPath(), $"yok_{Guid.NewGuid():N}.wav"), 1, 1, AudioFormat.Wav, 1);

        Assert.Throws<AudioFileNotFoundException>(() => engine.PlayPreview(track));
        Assert.False(engine.IsPreviewPlaying);
    }

    [Fact]
    public void Preview_ShouldPlayAndStopWithoutTouchingSlots()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"micbridge_prev_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "ton.wav");
        try
        {
            using (var writer = new WaveFileWriter(path, new WaveFormat(48000, 16, 1)))
                writer.WriteSamples(Enumerable.Repeat(0.3f, 48000).ToArray(), 0, 48000);

            using var engine = new NAudioEngine(openDefaultOutput: false);
            var track = new AudioTrack("Ton", path, 1, 94, AudioFormat.Wav, 1);

            engine.PlayPreview(track);
            Assert.True(engine.IsPreviewPlaying);
            for (int slot = 1; slot <= NAudioEngine.SlotCount; slot++)
                Assert.False(engine.IsSlotPlaying(slot));

            // A second preview replaces the first one instead of layering.
            engine.PlayPreview(track);
            Assert.True(engine.IsPreviewPlaying);

            engine.StopPreview();
            Assert.False(engine.IsPreviewPlaying);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
