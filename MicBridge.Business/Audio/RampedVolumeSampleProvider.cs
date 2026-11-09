namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Ana ses seviyesi. Yeni değere ~20 ms'lik doğrusal rampayla geçer; böylece kaydırıcı sürüklenirken
/// kazanç basamak basamak değişip cızırtı (zipper noise) yapmaz.
/// </summary>
public sealed class RampedVolumeSampleProvider : ISampleProvider
{
    public const double RampMs = 20.0;

    private readonly ISampleProvider _source;
    private readonly int _channels;
    private readonly float _step;
    private float _target = 1f;
    private float _gain = 1f;

    public RampedVolumeSampleProvider(ISampleProvider source)
    {
        _source = source;
        _channels = source.WaveFormat.Channels;
        _step = (float)(1000.0 / (RampMs * source.WaveFormat.SampleRate));
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    /// <summary>Hedef ses seviyesi (0.0 - 1.0).</summary>
    public float Volume
    {
        get => Volatile.Read(ref _target);
        set
        {
            if (float.IsNaN(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Ses seviyesi 0.0 ile 1.0 arasında olmalıdır.");

            Volatile.Write(ref _target, value);
        }
    }

    public float CurrentGain => _gain;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        float target = Volatile.Read(ref _target);

        for (int i = offset; i < offset + read; i += _channels)
        {
            if (_gain < target)
                _gain = Math.Min(target, _gain + _step);
            else if (_gain > target)
                _gain = Math.Max(target, _gain - _step);

            for (int c = 0; c < _channels; c++)
                buffer[i + c] *= _gain;
        }

        return read;
    }
}
