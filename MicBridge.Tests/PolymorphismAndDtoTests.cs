namespace MicBridge.Tests;

using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using Xunit;

public class PolymorphismAndDtoTests
{
    [Fact]
    public void BaseEntity_GetSummary_Polymorphism_ShouldReturnSubclassSpecificTurkishDescriptions()
    {
        // Çok biçimlilik (Polymorphism) testi: List<BaseEntity> koleksiyonu üzerinde sanal GetSummary çağrısı
        var entities = new List<BaseEntity>
        {
            new Category("Oyun Sesleri") { Id = 1 },
            new AudioTrack("Zafer Fanfarı", @"C:\tracks\victory.wav", 12.5, 2048, AudioFormat.Wav, 1) { Id = 10, PlayCount = 3 },
            new Tag("retro") { Id = 20 },
            new SoundboardSlot(2) { Id = 30, AudioTrackId = 10, Volume = 0.8f },
            new VoicePreset("Canavar") { Id = 40, PitchShiftSemitones = -6.0, IsAiGenerated = false },
            new ActivityLog(ActivityType.Play, "Canavar efekti etkinleştirildi") { Id = 50 }
        };

        var summaries = new List<string>();
        foreach (var entity in entities)
        {
            string summary = entity.GetSummary();
            Assert.False(string.IsNullOrWhiteSpace(summary));
            summaries.Add(summary);
        }

        Assert.Contains(summaries, s => s.StartsWith("Kategori: Oyun Sesleri"));
        Assert.Contains(summaries, s => s.StartsWith("Ses Parçası: Zafer Fanfarı"));
        Assert.Contains(summaries, s => s.StartsWith("Etiket: #retro"));
        Assert.Contains(summaries, s => s.StartsWith("Favori 2:"));
        Assert.Contains(summaries, s => s.StartsWith("Ses Efekti: Canavar"));
        Assert.Contains(summaries, s => s.Contains("Play: Canavar efekti etkinleştirildi"));
    }

    [Fact]
    public void AiPresetSuggestion_ToVoicePreset_ShouldClampValuesAndSetAiGeneratedFlag()
    {
        // Sınır değerleri aşan yapay zeka çıktısının güvenli aralıklara kırpılması (clamping) testi
        var extremeSuggestion = new AiPresetSuggestion(
            PresetName: "Aşırı Derin Canavar ve Robot Efekti 1234567890 1234567890 1234567890", // > 50 karakter
            PitchShiftSemitones: 30.0,       // > 12
            GateThresholdDb: -150.0,         // < -90
            EqLowGainDb: -40.0,              // < -18
            EqMidGainDb: 50.0,               // > 18
            EqHighGainDb: -25.0,             // < -18
            Description: "Aşırı parametrelerle test",
            LimiterThresholdDb: 10.0         // > 0
        );

        var preset = extremeSuggestion.ToVoicePreset();

        Assert.True(preset.IsAiGenerated);
        Assert.Equal(12.0, preset.PitchShiftSemitones);
        Assert.Equal(-90.0, preset.GateThresholdDb);
        Assert.Equal(-18.0, preset.EqLowGainDb);
        Assert.Equal(18.0, preset.EqMidGainDb);
        Assert.Equal(-18.0, preset.EqHighGainDb);
        Assert.Equal(0.0, preset.LimiterThresholdDb);
        Assert.True(preset.PresetName.Length <= 50);
        Assert.Equal("Aşırı parametrelerle test", preset.Description);
    }

    [Fact]
    public void CustomExceptions_ShouldCarryTurkishUserMessagesAndDiagnosticProperties()
    {
        var fileNotFound = new AudioFileNotFoundException(@"C:\missing\sound.mp3");
        Assert.Equal(@"C:\missing\sound.mp3", fileNotFound.FilePath);
        Assert.Contains("bulunamadı", fileNotFound.UserMessage);

        var slotAssigned = new SlotAlreadyAssignedException(7);
        Assert.Equal(7, slotAssigned.SlotNumber);
        Assert.Contains("Slot 7", slotAssigned.UserMessage);

        var entityNotFound = new EntityNotFoundException("AudioTrack", 99);
        Assert.Equal("AudioTrack", entityNotFound.EntityName);
        Assert.Equal(99, entityNotFound.EntityId);
        Assert.Contains("AudioTrack kaydı bulunamadı", entityNotFound.UserMessage);
    }
}
