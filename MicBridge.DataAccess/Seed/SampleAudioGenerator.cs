using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MicBridge.DataAccess.Seed;

/// <summary>
/// Metadata describing a generated studio sample WAV file.
/// </summary>
public sealed record GeneratedSampleInfo(
    string FileName,
    string FullPath,
    double DurationSeconds,
    double FileSizeKb);

/// <summary>
/// Pure C# 16-bit PCM mono 44100 Hz WAV synthesizer that generates 9 crisp studio sound effects
/// with zero external dependencies. Existing files are preserved for fast, idempotent startup.
/// </summary>
public static class SampleAudioGenerator
{
    public const int SampleRate = 44100;
    public const short Channels = 1;
    public const short BitsPerSample = 16;

    /// <summary>
    /// Ensures all 9 starter studio WAV files exist inside <paramref name="samplesDirectory"/>
    /// and returns metadata for each file keyed by file name.
    /// </summary>
    public static IReadOnlyDictionary<string, GeneratedSampleInfo> EnsureSamplesGenerated(string samplesDirectory)
    {
        if (string.IsNullOrWhiteSpace(samplesDirectory))
        {
            throw new ArgumentException("Samples directory cannot be empty.", nameof(samplesDirectory));
        }

        Directory.CreateDirectory(samplesDirectory);

        var specs = new (string FileName, double DurationSeconds, Func<double, short[]> Generator)[]
        {
            ("victory_fanfare.wav", 1.20, GenerateVictoryFanfare),
            ("applause_chime.wav", 1.30, GenerateApplauseChime),
            ("retro_laser.wav", 0.50, GenerateRetroLaser),
            ("dramatic_horn.wav", 1.10, GenerateDramaticHorn),
            ("comedy_rimshot.wav", 0.85, GenerateComedyRimshot),
            ("stream_alert.wav", 0.75, GenerateStreamAlert),
            ("radio_roger.wav", 0.45, GenerateRadioRoger),
            ("game_powerup.wav", 0.80, GenerateGamePowerup),
            ("studio_intro_pad.wav", 1.80, GenerateStudioIntroPad)
        };

        var results = new Dictionary<string, GeneratedSampleInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var (fileName, durationSeconds, generator) in specs)
        {
            var fullPath = Path.Combine(samplesDirectory, fileName);
            if (!File.Exists(fullPath) || new FileInfo(fullPath).Length < 44)
            {
                var samples = generator(durationSeconds);
                WriteWavFile(fullPath, samples);
            }

            var fileInfo = new FileInfo(fullPath);
            var sizeKb = Math.Round(fileInfo.Length / 1024.0, 2);
            results[fileName] = new GeneratedSampleInfo(fileName, fullPath, durationSeconds, sizeKb);
        }

        return results;
    }

    private static short[] GenerateVictoryFanfare(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Bright C5 - E5 - G5 - C6 arpeggio with harmonic shimmer
        var notes = new (double Start, double Length, double Freq)[]
        {
            (0.00, 0.22, 523.25),
            (0.16, 0.22, 659.25),
            (0.32, 0.24, 783.99),
            (0.48, 0.70, 1046.50),
            (0.48, 0.70, 523.25),
            (0.48, 0.70, 659.25),
            (0.48, 0.70, 783.99)
        };

        foreach (var (start, length, freq) in notes)
        {
            AddTone(buffer, start, length, freq, 0.28, harmonic2: 0.35, harmonic3: 0.15, attack: 0.012, decayRate: 3.2);
        }

        return NormalizeToPcm16(buffer, 0.88);
    }

    private static short[] GenerateApplauseChime(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Warm celebratory major-9th bell chime
        var freqs = new[] { 523.25, 659.25, 783.99, 987.77, 1174.66 };
        for (int i = 0; i < freqs.Length; i++)
        {
            AddTone(buffer, i * 0.075, duration - i * 0.075, freqs[i], 0.22, harmonic2: 0.25, harmonic3: 0.10, attack: 0.015, decayRate: 2.6);
        }

        return NormalizeToPcm16(buffer, 0.85);
    }

    private static short[] GenerateRetroLaser(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];
        double phase = 0.0;

        for (int i = 0; i < count; i++)
        {
            double t = (double)i / SampleRate;
            double progress = t / duration;
            double freq = 1650.0 * Math.Pow(0.09, progress);
            phase += 2.0 * Math.PI * freq / SampleRate;

            double env = Envelope(t, duration, 0.005, 0.08) * Math.Exp(-2.2 * progress);
            double wave = 0.7 * Math.Sin(phase) + 0.3 * Math.Sign(Math.Sin(phase));
            buffer[i] = wave * env;
        }

        return NormalizeToPcm16(buffer, 0.85);
    }

    private static short[] GenerateDramaticHorn(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Deep brassy synth swell (D2 + A2 + D3)
        double[] freqs = { 73.42, 110.00, 146.83, 220.00 };
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / SampleRate;
            double env = Envelope(t, duration, 0.14, 0.25);
            double sample = 0.0;

            for (int f = 0; f < freqs.Length; f++)
            {
                double freq = freqs[f];
                double phase = 2.0 * Math.PI * freq * t;
                // Saw-like brass harmonics
                sample += (Math.Sin(phase) + 0.5 * Math.Sin(2 * phase) + 0.3 * Math.Sin(3 * phase) + 0.18 * Math.Sin(4 * phase)) * (1.0 / (f + 1.2));
            }

            buffer[i] = Math.Tanh(sample * 0.9) * env;
        }

        return NormalizeToPcm16(buffer, 0.88);
    }

    private static short[] GenerateComedyRimshot(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];
        var rng = new Random(42);

        // Beat 1: Ba (tom hit at 0.00s)
        AddDrumHit(buffer, 0.00, 0.14, 195.0, 95.0, 0.75, rng, noiseMix: 0.25);
        // Beat 2: Dum (snare hit at 0.20s)
        AddDrumHit(buffer, 0.20, 0.16, 250.0, 140.0, 0.85, rng, noiseMix: 0.45);
        // Beat 3: Tss (crisp hi-hat/cymbal shimmer at 0.40s)
        int startIdx = (int)(0.40 * SampleRate);
        int lenIdx = count - startIdx;
        for (int i = 0; i < lenIdx; i++)
        {
            double t = (double)i / SampleRate;
            double noise = rng.NextDouble() * 2.0 - 1.0;
            double metallic = Math.Sin(2.0 * Math.PI * 5200.0 * t) * 0.25 + Math.Sin(2.0 * Math.PI * 7600.0 * t) * 0.20;
            double env = Math.Exp(-8.5 * t) * Envelope(t, (double)lenIdx / SampleRate, 0.003, 0.05);
            buffer[startIdx + i] += (noise * 0.65 + metallic) * env * 0.65;
        }

        return NormalizeToPcm16(buffer, 0.88);
    }

    private static short[] GenerateStreamAlert(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Clean 2-note glass bell (A5 -> E6)
        AddTone(buffer, 0.00, 0.35, 880.00, 0.45, harmonic2: 0.18, harmonic3: 0.06, attack: 0.008, decayRate: 5.5);
        AddTone(buffer, 0.22, 0.52, 1318.51, 0.50, harmonic2: 0.16, harmonic3: 0.05, attack: 0.008, decayRate: 4.5);

        return NormalizeToPcm16(buffer, 0.85);
    }

    private static short[] GenerateRadioRoger(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Crisp walkie-talkie 2-tone roger beep
        AddTone(buffer, 0.02, 0.11, 1480.0, 0.60, harmonic2: 0.05, harmonic3: 0.0, attack: 0.004, decayRate: 1.5);
        AddTone(buffer, 0.16, 0.18, 1975.5, 0.60, harmonic2: 0.05, harmonic3: 0.0, attack: 0.004, decayRate: 1.8);

        return NormalizeToPcm16(buffer, 0.82);
    }

    private static short[] GenerateGamePowerup(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Ascending 8-bit chiptune arpeggio
        double[] freqs = { 392.00, 493.88, 587.33, 783.99, 987.77, 1174.66 };
        double step = 0.095;
        for (int n = 0; n < freqs.Length; n++)
        {
            double start = n * step;
            double len = (n == freqs.Length - 1) ? duration - start : step * 1.15;
            int startIdx = (int)(start * SampleRate);
            int endIdx = Math.Min(count, startIdx + (int)(len * SampleRate));

            for (int i = startIdx; i < endIdx; i++)
            {
                double t = (double)(i - startIdx) / SampleRate;
                double env = Envelope(t, len, 0.004, 0.025);
                double sq = Math.Sin(2.0 * Math.PI * freqs[n] * t) >= 0 ? 0.6 : -0.6;
                double tri = Math.Sin(2.0 * Math.PI * freqs[n] * t) * 0.4;
                buffer[i] += (sq * 0.55 + tri) * env * 0.5;
            }
        }

        return NormalizeToPcm16(buffer, 0.82);
    }

    private static short[] GenerateStudioIntroPad(double duration)
    {
        var count = (int)(SampleRate * duration);
        var buffer = new double[count];

        // Warm mellow Rhodes-like Cmaj7 chord pad (C4, E4, G4, B4) with gentle tremolo
        double[] freqs = { 261.63, 329.63, 392.00, 493.88 };
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / SampleRate;
            double env = Envelope(t, duration, 0.18, 0.45);
            double tremolo = 0.88 + 0.12 * Math.Sin(2.0 * Math.PI * 3.5 * t);
            double sample = 0.0;

            foreach (var freq in freqs)
            {
                double p = 2.0 * Math.PI * freq * t;
                sample += Math.Sin(p) + 0.22 * Math.Sin(2.0 * p) * Math.Exp(-1.8 * t);
            }

            buffer[i] = sample * env * tremolo * 0.25;
        }

        return NormalizeToPcm16(buffer, 0.85);
    }

    private static void AddTone(
        double[] buffer,
        double startSec,
        double lengthSec,
        double freq,
        double amplitude,
        double harmonic2,
        double harmonic3,
        double attack,
        double decayRate)
    {
        int startIdx = Math.Max(0, (int)(startSec * SampleRate));
        int endIdx = Math.Min(buffer.Length, startIdx + (int)(lengthSec * SampleRate));

        for (int i = startIdx; i < endIdx; i++)
        {
            double t = (double)(i - startIdx) / SampleRate;
            double env = Envelope(t, lengthSec, attack, 0.03) * Math.Exp(-decayRate * t);
            double p = 2.0 * Math.PI * freq * t;
            double wave = Math.Sin(p) + harmonic2 * Math.Sin(2.0 * p) + harmonic3 * Math.Sin(3.0 * p);
            buffer[i] += wave * env * amplitude;
        }
    }

    private static void AddDrumHit(
        double[] buffer,
        double startSec,
        double lengthSec,
        double startFreq,
        double endFreq,
        double amplitude,
        Random rng,
        double noiseMix)
    {
        int startIdx = Math.Max(0, (int)(startSec * SampleRate));
        int endIdx = Math.Min(buffer.Length, startIdx + (int)(lengthSec * SampleRate));
        double phase = 0.0;

        for (int i = startIdx; i < endIdx; i++)
        {
            double t = (double)(i - startIdx) / SampleRate;
            double progress = t / lengthSec;
            double freq = startFreq + (endFreq - startFreq) * progress;
            phase += 2.0 * Math.PI * freq / SampleRate;

            double env = Math.Exp(-14.0 * t);
            double tone = Math.Sin(phase);
            double noise = rng.NextDouble() * 2.0 - 1.0;
            buffer[i] += ((1.0 - noiseMix) * tone + noiseMix * noise) * env * amplitude;
        }
    }

    private static double Envelope(double t, double total, double attack, double release)
    {
        double a = attack > 0 && t < attack ? t / attack : 1.0;
        double r = release > 0 && t > total - release ? Math.Max(0.0, (total - t) / release) : 1.0;
        return a * r;
    }

    private static short[] NormalizeToPcm16(double[] buffer, double targetPeak)
    {
        double maxAbs = 0.0;
        for (int i = 0; i < buffer.Length; i++)
        {
            double abs = Math.Abs(buffer[i]);
            if (abs > maxAbs)
            {
                maxAbs = abs;
            }
        }

        double scale = maxAbs > 1e-6 ? (targetPeak * short.MaxValue) / maxAbs : 0.0;
        var pcm = new short[buffer.Length];
        for (int i = 0; i < buffer.Length; i++)
        {
            double val = Math.Clamp(buffer[i] * scale, short.MinValue, short.MaxValue);
            pcm[i] = (short)Math.Round(val);
        }

        return pcm;
    }

    private static void WriteWavFile(string path, short[] samples)
    {
        int dataByteLength = samples.Length * (BitsPerSample / 8);
        int byteRate = SampleRate * Channels * (BitsPerSample / 8);
        short blockAlign = (short)(Channels * (BitsPerSample / 8));

        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: false);

        // RIFF header
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataByteLength);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));

        // fmt subchunk
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16); // PCM chunk size
        writer.Write((short)1); // AudioFormat = 1 (PCM)
        writer.Write(Channels);
        writer.Write(SampleRate);
        writer.Write(byteRate);
        writer.Write(blockAlign);
        writer.Write(BitsPerSample);

        // data subchunk
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataByteLength);

        for (int i = 0; i < samples.Length; i++)
        {
            writer.Write(samples[i]);
        }
    }
}
