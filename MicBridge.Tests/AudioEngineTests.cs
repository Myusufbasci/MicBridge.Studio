namespace MicBridge.Tests;

using MicBridge.Business.Audio;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Xunit;

/// <summary>
/// Ses motorunun DSP parçaları ve slot mantığı için çevrimdışı (ses aygıtı gerektirmeyen) testler.
/// </summary>
public class AudioEngineTests
{
    private const int Rate = AudioFormats.SampleRate;

    /// <summary>Sabit değerli stereo test kaynağı; değer test sırasında değiştirilebilir.</summary>
    private sealed class ConstantSource : ISampleProvider
    {
        public float Value { get; set; }
        public WaveFormat WaveFormat => AudioFormats.Shared;

        public int Read(float[] buffer, int offset, int count)
        {
            Array.Fill(buffer, Value, offset, count);
            return count;
        }
    }

    private sealed class ArraySource : ISampleProvider
    {
        private readonly float[] _data;
        private int _position;

        public ArraySource(float[] data) => _data = data;
        public WaveFormat WaveFormat => AudioFormats.Shared;

        public int Read(float[] buffer, int offset, int count)
        {
            int n = Math.Min(count, _data.Length - _position);
            Array.Copy(_data, _position, buffer, offset, n);
            _position += n;
            return n;
        }
    }

    private static float[] ReadSeconds(ISampleProvider provider, double seconds)
    {
        var buffer = new float[(int)(seconds * Rate) * 2];
        int read = provider.Read(buffer, 0, buffer.Length);
        return buffer[..read];
    }

    private static float Peak(float[] samples) => samples.Length == 0 ? 0f : samples.Max(Math.Abs);

    private static SignalGenerator Sine(double gain, double frequency = 440) =>
        new(Rate, 2) { Type = SignalGeneratorType.Sin, Gain = gain, Frequency = frequency };

    [Fact]
    public void NoiseGate_ShouldOpenAboveThresholdAndCloseBelowIt()
    {
        var source = Sine(0.5);
        var gate = new NoiseGateSampleProvider(source, -40.0);

        ReadSeconds(gate, 0.05);
        Assert.Equal(1f, gate.CurrentGain);
        Assert.True(Peak(ReadSeconds(gate, 0.05)) > 0.45f);

        source.Gain = 0.001; // -60 dBFS, below the -40 dB threshold
        ReadSeconds(gate, 0.3); // hold (50 ms) + release (80 ms)
        Assert.Equal(0f, gate.CurrentGain);
        Assert.Equal(0f, Peak(ReadSeconds(gate, 0.05)));
    }

    [Fact]
    public void ThreeBandEq_AtZeroDb_ShouldBeIdentity()
    {
        var random = new Random(42);
        var input = Enumerable.Range(0, Rate * 2).Select(_ => (float)(random.NextDouble() * 1.6 - 0.8)).ToArray();
        var eq = new ThreeBandEqSampleProvider(new ArraySource((float[])input.Clone()), 0, 0, 0);

        var output = new float[input.Length];
        Assert.Equal(input.Length, eq.Read(output, 0, output.Length));
        for (int i = 0; i < input.Length; i++)
            Assert.True(Math.Abs(output[i] - input[i]) < 1e-4, $"Örnek {i}: {output[i]} != {input[i]}");
    }

    [Fact]
    public void ThreeBandEq_LowBoost_ShouldRaiseBassLevel()
    {
        var eq = new ThreeBandEqSampleProvider(Sine(0.1, 60), 12, 0, 0);
        ReadSeconds(eq, 0.2); // let the filter settle
        Assert.True(Peak(ReadSeconds(eq, 0.2)) > 0.3f);
    }

    [Fact]
    public void MasterVolume_ShouldRampWithoutSteps()
    {
        var master = new RampedVolumeSampleProvider(new ConstantSource { Value = 1f });
        master.Volume = 0f;

        var ramp = ReadSeconds(master, RampedVolumeSampleProvider.RampMs / 1000.0 / 2);
        Assert.InRange(ramp[^1], 0.4f, 0.6f);
        for (int i = 2; i < ramp.Length; i += 2)
            Assert.True(ramp[i - 2] - ramp[i] < 0.002f, "Kazanç tek seferde büyük bir basamakla düşmemeli.");

        ReadSeconds(master, 0.02);
        Assert.Equal(0f, master.CurrentGain);
        Assert.Throws<ArgumentOutOfRangeException>(() => master.Volume = 1.1f);
    }

    [Fact]
    public void DuckingGain_ShouldRampToRemainingLevelAndBack()
    {
        bool ducking = true;
        var gain = new DuckingGainSampleProvider(new ConstantSource { Value = 1f }, () => ducking) { DuckingAmount = 0.75f };

        var attack = ReadSeconds(gain, 0.01);
        Assert.True(attack[^1] > 0.25f, "Kısma anlık değil, rampalı olmalı.");
        ReadSeconds(gain, 0.02);
        Assert.Equal(0.25f, gain.CurrentGain, 4);

        ducking = false;
        ReadSeconds(gain, 0.1);
        Assert.True(gain.CurrentGain < 1f, "Geri açılma yavaş olmalı (~300 ms).");
        ReadSeconds(gain, 0.25);
        Assert.Equal(1f, gain.CurrentGain, 4);

        gain.Muted = true;
        ReadSeconds(gain, 0.05);
        Assert.Equal(0f, gain.CurrentGain);
        Assert.Throws<ArgumentOutOfRangeException>(() => gain.DuckingAmount = 1.5f);
    }

    [Fact]
    public void PeakLimiter_ShouldNeverExceedThreshold()
    {
        var limiter = new PeakLimiterSampleProvider(Sine(2.0), -1.0);
        float threshold = AudioFormats.DbToLinear(-1.0);

        var output = ReadSeconds(limiter, 1.0);
        Assert.True(Peak(output) <= threshold, $"Tepe {Peak(output)} > eşik {threshold}");
        Assert.True(Peak(output) > threshold * 0.9f);
    }

    [Fact]
    public void Metering_ShouldReportPeakAndDecayOnRead()
    {
        var meter = new PeakMeterSampleProvider(new ConstantSource { Value = -0.5f });
        ReadSeconds(meter, 0.01);

        Assert.Equal(0.5f, meter.ReadPeakAndDecay(), 4);
        Assert.True(meter.ReadPeakAndDecay() < 0.5f);
    }

    [Fact]
    public void Mixer_ShouldSumVoicesAndRemoveFinishedVoice()
    {
        var shortVoice = new SlotVoicePlayer(1, new CachedSound(Enumerable.Repeat(0.25f, 200).ToArray()), 1f, false, false);
        var longVoice = new SlotVoicePlayer(2, new CachedSound(Enumerable.Repeat(0.5f, 2000).ToArray()), 0.5f, false, false);
        shortVoice.Play();
        longVoice.Play();
        var mixer = new MixingSampleProvider(AudioFormats.Shared) { ReadFully = true };
        mixer.AddMixerInput(shortVoice);
        mixer.AddMixerInput(longVoice);

        var block = new float[200];
        mixer.Read(block, 0, block.Length);
        Assert.All(block, s => Assert.Equal(0.5f, s, 5)); // 0.25 + 0.5 * 0.5

        mixer.Read(block, 0, block.Length);
        Assert.True(shortVoice.IsFinished);
        Assert.Single(mixer.MixerInputs);
        Assert.All(block, s => Assert.Equal(0.25f, s, 5));
    }

    [Fact]
    public void SlotVoice_StopShouldFadeOutAndFinish()
    {
        var voice = new SlotVoicePlayer(1, new CachedSound(Enumerable.Repeat(1f, Rate * 2).ToArray()), 1f, true, true);
        voice.Play();
        ReadSeconds(voice, 0.01);

        voice.Stop();
        Assert.False(voice.IsPlaying);
        var tail = ReadSeconds(voice, 0.05);
        Assert.True(voice.IsFinished);
        Assert.InRange(tail.Length, 1, Rate / 100 * 2);
        Assert.True(tail[^1] < 0.01f, "Durdurma kısılarak bitmeli (tıklama olmamalı).");
    }

    [Fact]
    public void SlotVoice_Loop_ShouldKeepPlayingPastTheEnd()
    {
        var voice = new SlotVoicePlayer(1, new CachedSound(new[] { 0.1f, 0.1f, 0.2f, 0.2f }), 1f, true, false);
        voice.Play();
        var buffer = new float[100];

        Assert.Equal(100, voice.Read(buffer, 0, buffer.Length));
        Assert.True(voice.IsPlaying);
    }

    [Fact]
    public void Engine_MasterVolumeAndDucking_ShouldBeValidated()
    {
        using var engine = new NAudioEngine(openDefaultOutput: false);

        engine.SetMasterVolume(0.5f);
        Assert.Throws<InvalidAudioVolumeException>(() => engine.SetMasterVolume(1.5f));
        Assert.Throws<InvalidAudioVolumeException>(() => engine.SetMasterVolume(-0.1f));
        Assert.Throws<InvalidAudioVolumeException>(() => engine.DuckingAmount = 2f);
        Assert.Throws<ArgumentOutOfRangeException>(() => engine.PlaySlot(4));
        Assert.Throws<InvalidAudioVolumeException>(() => engine.MicrophoneVolume = 1.2f);
        Assert.False(engine.IsOutputActive);
    }

    [Fact]
    public void Engine_LoadSlotWithMissingFile_ShouldThrow()
    {
        using var engine = new NAudioEngine(openDefaultOutput: false);
        string missing = Path.Combine(Path.GetTempPath(), $"yok_{Guid.NewGuid():N}.wav");
        var slot = new SoundboardSlot(2)
        {
            AudioTrackId = 1,
            AudioTrack = new AudioTrack("Eksik", missing, 1, 1, AudioFormat.Wav, 1),
        };

        var ex = Assert.Throws<AudioFileNotFoundException>(() => engine.LoadSlot(slot));
        Assert.Equal(missing, ex.FilePath);
    }

    [Fact]
    public void Engine_LoadSlot_ShouldDecodeWavToSharedFormatAndPlay()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"micbridge_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "ton.wav");
        try
        {
            // 0.5 s, 44.1 kHz mono 16-bit: exercises both resampling and mono -> stereo.
            using (var writer = new WaveFileWriter(path, new WaveFormat(44100, 16, 1)))
            {
                var tone = new SignalGenerator(44100, 1) { Gain = 0.5, Frequency = 440 }.Take(TimeSpan.FromSeconds(0.5));
                var samples = new float[22050];
                int read = tone.Read(samples, 0, samples.Length);
                writer.WriteSamples(samples, 0, read);
            }

            var sound = CachedSound.FromFile(path);
            Assert.Equal(AudioFormats.Shared, sound.WaveFormat);
            Assert.InRange(sound.DurationSeconds, 0.49, 0.51);
            Assert.InRange(Peak(sound.AudioData), 0.4f, 0.6f);

            using var engine = new NAudioEngine(openDefaultOutput: false);
            var slot = new SoundboardSlot(3)
            {
                AudioTrackId = 1,
                AudioTrack = new AudioTrack("Ton", path, 0.5, 44, AudioFormat.Wav, 1),
                Volume = 0.8f,
            };
            engine.LoadSlot(slot);
            engine.PlaySlot(3);
            Assert.True(engine.IsSlotPlaying(3));
            Assert.Equal(TimeSpan.Zero, engine.GetSlotPosition(3)); // nothing pulls audio offline

            engine.StopSlot(3);
            Assert.False(engine.IsSlotPlaying(3));
            Assert.Equal(TimeSpan.Zero, engine.GetSlotPosition(3));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void DuckingGain_Volume_ScalesMicrophoneBeforeDucking()
    {
        bool ducking = false;
        var gain = new DuckingGainSampleProvider(new ConstantSource { Value = 1f }, () => ducking) { Volume = 0.5f, DuckingAmount = 0.5f };
        ReadSeconds(gain, 0.5);
        Assert.Equal(0.5f, gain.CurrentGain, 3);

        ducking = true;
        ReadSeconds(gain, 0.1);
        Assert.Equal(0.25f, gain.CurrentGain, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => gain.Volume = -0.1f);
    }

    [Fact]
    public void PeakSummary_ShouldNormaliseBucketsAndReportSampleRate()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"micbridge_peaks_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "iki_bolum.wav");
        try
        {
            // First half loud (0.8), second half quiet (0.2): 44.1 kHz mono.
            using (var writer = new WaveFileWriter(path, new WaveFormat(44100, 16, 1)))
            {
                writer.WriteSamples(Enumerable.Repeat(0.8f, 44100).ToArray(), 0, 44100);
                writer.WriteSamples(Enumerable.Repeat(0.2f, 44100).ToArray(), 0, 44100);
            }

            var summary = AudioPeakSummary.Read(path, 10);

            Assert.Equal(44100, summary.SampleRate);
            Assert.Equal(10, summary.Peaks.Length);
            Assert.Equal(1f, summary.Peaks[0], 2);
            Assert.Equal(0.25f, summary.Peaks[^1], 2);
            Assert.Throws<AudioDecodeException>(() => AudioPeakSummary.Read(Path.Combine(folder, "yok.wav"), 10));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("CABLE Input (VB-Audio Virtual Cable)", true)]
    [InlineData("VoiceMeeter Input", true)]
    [InlineData("Hoparlör (Realtek(R) Audio)", false)]
    public void IsVirtualCableName_ShouldDetectKnownCables(string name, bool expected)
    {
        Assert.Equal(expected, NAudioEngine.IsVirtualCableName(name));
    }
}
