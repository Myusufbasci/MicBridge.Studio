using System;
using NAudio.Wave;

namespace MicBridge.Business.Audio;

/// <summary>
/// Lock-free real-time audio meter computing smoothed Peak and RMS levels in [0.0, 1.0] and dBFS
/// without blocking NAudio callbacks.
/// </summary>
public sealed class MeteringSampleProvider : ISampleProvider
{
    private const float MinDb = -96.0f;
    private const float SmoothingDecay = 0.72f;

    private readonly ISampleProvider _source;
    private volatile float _peak;
    private volatile float _rms;
    private volatile bool _isClipping;

    public MeteringSampleProvider(ISampleProvider source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public float Peak => _peak;

    public float Rms => _rms;

    public float PeakDb => LinearToDb(_peak);

    public float RmsDb => LinearToDb(_rms);

    public bool IsClipping => _isClipping;

    public int Read(float[] buffer, int offset, int count)
    {
        var samplesRead = _source.Read(buffer, offset, count);
        if (samplesRead <= 0)
        {
            _peak *= SmoothingDecay;
            _rms *= SmoothingDecay;
            _isClipping = false;
            return samplesRead;
        }

        var blockPeak = 0f;
        double sumSquares = 0;

        for (var i = 0; i < samplesRead; i++)
        {
            var sample = buffer[offset + i];
            var abs = MathF.Abs(sample);
            if (abs > blockPeak)
            {
                blockPeak = abs;
            }

            sumSquares += sample * sample;
        }

        var blockRms = MathF.Sqrt((float)(sumSquares / samplesRead));
        var normalizedPeak = Math.Clamp(blockPeak, 0f, 1f);
        var normalizedRms = Math.Clamp(blockRms, 0f, 1f);

        // Instant rise, smooth release for responsive LED VU meters
        _peak = normalizedPeak >= _peak ? normalizedPeak : (_peak * SmoothingDecay) + (normalizedPeak * (1f - SmoothingDecay));
        _rms = normalizedRms >= _rms ? normalizedRms : (_rms * SmoothingDecay) + (normalizedRms * (1f - SmoothingDecay));
        _isClipping = blockPeak >= 0.99f;

        return samplesRead;
    }

    public void Reset()
    {
        _peak = 0f;
        _rms = 0f;
        _isClipping = false;
    }

    public static float LinearToDb(float linear)
    {
        if (linear <= 1e-5f)
        {
            return MinDb;
        }

        return Math.Clamp(20.0f * MathF.Log10(linear), MinDb, 0.0f);
    }
}
