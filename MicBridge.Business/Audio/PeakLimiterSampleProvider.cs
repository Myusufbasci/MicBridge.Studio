namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Son çıkışın asla kırpılmamasını (clipping) sağlayan basit tepe sınırlayıcı: anlık kazanç düşürme,
/// ~50 ms'de geri toparlanma ve eşikte kesin tavan.
/// </summary>
public sealed class PeakLimiterSampleProvider : ISampleProvider
{
    public const double DefaultThresholdDb = -1.0;
    private const double ReleaseMs = 50.0;

    private readonly ISampleProvider _source;
    private readonly int _channels;
    private readonly float _releaseCoefficient;
    private float _threshold;
    private float _gain = 1f;

    public PeakLimiterSampleProvider(ISampleProvider source, double thresholdDb = DefaultThresholdDb)
    {
        _source = source;
        _channels = source.WaveFormat.Channels;
        _releaseCoefficient = (float)(1.0 - Math.Exp(-1000.0 / (ReleaseMs * source.WaveFormat.SampleRate)));
        ThresholdDb = thresholdDb;
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public double ThresholdDb
    {
        get => 20.0 * Math.Log10(Volatile.Read(ref _threshold));
        set
        {
            if (double.IsNaN(value) || value < -30.0 || value > 0.0)
                throw new ArgumentOutOfRangeException(nameof(value), "Limiter eşik değeri -30 dB ile 0 dB arasında olmalıdır.");

            Volatile.Write(ref _threshold, AudioFormats.DbToLinear(value));
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        float threshold = Volatile.Read(ref _threshold);

        for (int i = offset; i < offset + read; i += _channels)
        {
            float peak = 0f;
            for (int c = 0; c < _channels; c++)
                peak = Math.Max(peak, Math.Abs(buffer[i + c]));

            float needed = peak > threshold ? threshold / peak : 1f;
            _gain = Math.Min(needed, _gain + (1f - _gain) * _releaseCoefficient);

            // The clamp only absorbs float rounding at the ceiling.
            for (int c = 0; c < _channels; c++)
                buffer[i + c] = Math.Clamp(buffer[i + c] * _gain, -threshold, threshold);
        }

        return read;
    }
}
