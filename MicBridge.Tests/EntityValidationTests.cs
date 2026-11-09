namespace MicBridge.Tests;

using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using Xunit;

public class EntityValidationTests
{
    #region Category Tests

    [Fact]
    public void Category_ValidName_ShouldSetSuccessfully()
    {
        var category = new Category
        {
            Name = "  Oyun Efektleri  "
        };

        Assert.Equal("Oyun Efektleri", category.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")] // En az 2 karakter olmalı
    public void Category_InvalidName_ShouldThrowEntityValidationException(string invalidName)
    {
        var category = new Category();

        var ex = Assert.Throws<EntityValidationException>(() => category.Name = invalidName);
        Assert.False(string.IsNullOrWhiteSpace(ex.UserMessage));
        Assert.Equal(nameof(Category.Name), ex.PropertyName);
    }

    [Fact]
    public void Category_NameTooLong_ShouldThrowEntityValidationException()
    {
        var category = new Category();
        var tooLongName = new string('x', 51);

        var ex = Assert.Throws<EntityValidationException>(() => category.Name = tooLongName);
        Assert.Equal(nameof(Category.Name), ex.PropertyName);
    }

    #endregion

    #region AudioTrack Tests

    [Fact]
    public void AudioTrack_ValidProperties_ShouldSetSuccessfully()
    {
        var track = new AudioTrack
        {
            Title = "Laser Blast",
            FilePath = @"C:\audio\laser.wav",
            DurationSeconds = 4.2,
            FileSizeKb = 1024,
            Format = AudioFormat.Wav,
            CategoryId = 1,
            PlayCount = 5
        };

        Assert.Equal("Laser Blast", track.Title);
        Assert.Equal(@"C:\audio\laser.wav", track.FilePath);
        Assert.Equal(4.2, track.DurationSeconds);
        Assert.Equal(1024, track.FileSizeKb);
        Assert.Equal(5, track.PlayCount);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.5)]
    [InlineData(600.1)]
    public void AudioTrack_InvalidDuration_ShouldThrowEntityValidationException(double invalidDuration)
    {
        var track = new AudioTrack();

        var ex = Assert.Throws<EntityValidationException>(() => track.DurationSeconds = invalidDuration);
        Assert.Equal(nameof(AudioTrack.DurationSeconds), ex.PropertyName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AudioTrack_InvalidTitle_ShouldThrowEntityValidationException(string invalidTitle)
    {
        var track = new AudioTrack();

        var ex = Assert.Throws<EntityValidationException>(() => track.Title = invalidTitle);
        Assert.Equal(nameof(AudioTrack.Title), ex.PropertyName);
    }

    [Fact]
    public void AudioTrack_EmptyFilePath_ShouldThrowEntityValidationException()
    {
        var track = new AudioTrack();

        var ex = Assert.Throws<EntityValidationException>(() => track.FilePath = "   ");
        Assert.Equal(nameof(AudioTrack.FilePath), ex.PropertyName);
    }

    [Fact]
    public void AudioTrack_NegativeFileSize_ShouldThrowEntityValidationException()
    {
        var track = new AudioTrack();

        var ex = Assert.Throws<EntityValidationException>(() => track.FileSizeKb = -10);
        Assert.Equal(nameof(AudioTrack.FileSizeKb), ex.PropertyName);
    }

    #endregion

    #region Tag Tests & Normalisation

    [Fact]
    public void Tag_ValidName_ShouldSetSuccessfully()
    {
        var tag = new Tag
        {
            Name = "retro"
        };

        Assert.Equal("retro", tag.Name);
    }

    [Fact]
    public void Tag_Normalisation_ShouldStripHashAndLowerCaseAndTrim()
    {
        var tag1 = new Tag { Name = "#ROCK" };
        var tag2 = new Tag { Name = "  #SynthWave  " };
        var tag3 = new Tag { Name = "Ambient" };

        Assert.Equal("rock", tag1.Name);
        Assert.Equal("synthwave", tag2.Name);
        Assert.Equal("ambient", tag3.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("###")]
    public void Tag_InvalidName_ShouldThrowEntityValidationException(string invalidName)
    {
        var tag = new Tag();

        var ex = Assert.Throws<EntityValidationException>(() => tag.Name = invalidName);
        Assert.Equal(nameof(Tag.Name), ex.PropertyName);
    }

    [Fact]
    public void Tag_NameExceeds30Chars_ShouldThrowEntityValidationException()
    {
        var tag = new Tag();
        var tooLong = new string('a', 31);

        var ex = Assert.Throws<EntityValidationException>(() => tag.Name = tooLong);
        Assert.Equal(nameof(Tag.Name), ex.PropertyName);
    }

    #endregion

    #region SoundboardSlot & Volume Boundaries

    [Fact]
    public void SoundboardSlot_ValidSlotNumber_ShouldSetSuccessfully()
    {
        var slot = new SoundboardSlot { SlotNumber = 2 };
        Assert.Equal(2, slot.SlotNumber);
        Assert.False(slot.IsAssigned);

        slot.AudioTrackId = 42;
        Assert.True(slot.IsAssigned);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(32)]
    public void SoundboardSlot_InvalidSlotNumber_ShouldThrowEntityValidationException(int invalidSlot)
    {
        var slot = new SoundboardSlot();

        var ex = Assert.Throws<EntityValidationException>(() => slot.SlotNumber = invalidSlot);
        Assert.Equal(nameof(SoundboardSlot.SlotNumber), ex.PropertyName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(SoundboardSlot.MaxSlotNumber)]
    public void SoundboardSlot_FavoriteRange_IsOneToThree(int slotNumber)
    {
        Assert.Equal(3, SoundboardSlot.MaxSlotNumber);
        var slot = new SoundboardSlot(slotNumber);
        Assert.Equal(slotNumber, slot.SlotNumber);
        Assert.Equal($"Ctrl+Alt+{slotNumber}", SoundboardSlot.DefaultHotkeyFor(slotNumber));
    }

    [Theory]
    [InlineData(0.0f)]
    [InlineData(0.5f)]
    [InlineData(1.0f)]
    public void SoundboardSlot_ValidVolumeBoundaries_ShouldSetSuccessfully(float validVolume)
    {
        var slot = new SoundboardSlot();
        slot.Volume = validVolume;

        Assert.Equal(validVolume, slot.Volume);
    }

    [Theory]
    [InlineData(-0.01f)]
    [InlineData(1.01f)]
    [InlineData(-1.0f)]
    [InlineData(2.5f)]
    public void SoundboardSlot_InvalidVolumeBoundaries_ShouldThrowInvalidAudioVolumeException(float invalidVolume)
    {
        var slot = new SoundboardSlot();

        var ex = Assert.Throws<InvalidAudioVolumeException>(() => slot.Volume = invalidVolume);
        Assert.Equal(invalidVolume, ex.Volume);
        Assert.False(string.IsNullOrWhiteSpace(ex.UserMessage));
    }

    #endregion

    #region VoicePreset Tests

    [Fact]
    public void VoicePreset_ValidProperties_ShouldSetSuccessfully()
    {
        var preset = new VoicePreset
        {
            PresetName = "Radyo Spikeri",
            PitchShiftSemitones = 2.5,
            GateThresholdDb = -45.0,
            EqLowGainDb = -6.0,
            EqMidGainDb = 4.0,
            EqHighGainDb = -2.0,
            LimiterThresholdDb = -0.5
        };

        Assert.Equal("Radyo Spikeri", preset.PresetName);
        Assert.Equal(2.5, preset.PitchShiftSemitones);
        Assert.Equal(-45.0, preset.GateThresholdDb);
        Assert.Equal(-6.0, preset.EqLowGainDb);
        Assert.Equal(4.0, preset.EqMidGainDb);
        Assert.Equal(-2.0, preset.EqHighGainDb);
        Assert.Equal(-0.5, preset.LimiterThresholdDb);
    }

    [Theory]
    [InlineData(-12.1)]
    [InlineData(12.1)]
    public void VoicePreset_PitchOutOfRange_ShouldThrowEntityValidationException(double pitch)
    {
        var preset = new VoicePreset();
        var ex = Assert.Throws<EntityValidationException>(() => preset.PitchShiftSemitones = pitch);
        Assert.Equal(nameof(VoicePreset.PitchShiftSemitones), ex.PropertyName);
    }

    [Theory]
    [InlineData(-90.1)]
    [InlineData(0.1)]
    public void VoicePreset_GateOutOfRange_ShouldThrowEntityValidationException(double gate)
    {
        var preset = new VoicePreset();
        var ex = Assert.Throws<EntityValidationException>(() => preset.GateThresholdDb = gate);
        Assert.Equal(nameof(VoicePreset.GateThresholdDb), ex.PropertyName);
    }

    [Theory]
    [InlineData(-18.1)]
    [InlineData(18.1)]
    public void VoicePreset_EqOutOfRange_ShouldThrowEntityValidationException(double eq)
    {
        var preset = new VoicePreset();
        var ex = Assert.Throws<EntityValidationException>(() => preset.EqLowGainDb = eq);
        Assert.Equal(nameof(VoicePreset.EqLowGainDb), ex.PropertyName);
    }

    [Theory]
    [InlineData(-30.1)]
    [InlineData(0.1)]
    public void VoicePreset_LimiterOutOfRange_ShouldThrowEntityValidationException(double limiter)
    {
        var preset = new VoicePreset();
        var ex = Assert.Throws<EntityValidationException>(() => preset.LimiterThresholdDb = limiter);
        Assert.Equal(nameof(VoicePreset.LimiterThresholdDb), ex.PropertyName);
    }

    #endregion

    #region ActivityLog Tests

    [Fact]
    public void ActivityLog_ValidProperties_ShouldSetSuccessfully()
    {
        var log = new ActivityLog
        {
            ActionType = ActivityType.Play,
            Description = "Ses çalındı: Alkış Efekti",
            Details = "Slot 1 tetiklendi"
        };

        Assert.Equal(ActivityType.Play, log.ActionType);
        Assert.Equal("Ses çalındı: Alkış Efekti", log.Description);
        Assert.Equal("Slot 1 tetiklendi", log.Details);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ActivityLog_EmptyDescription_ShouldThrowEntityValidationException(string emptyDescription)
    {
        var log = new ActivityLog();
        var ex = Assert.Throws<EntityValidationException>(() => log.Description = emptyDescription);
        Assert.Equal(nameof(ActivityLog.Description), ex.PropertyName);
    }

    #endregion
}
