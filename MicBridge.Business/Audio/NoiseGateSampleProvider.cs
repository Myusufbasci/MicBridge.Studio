namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Eşiğin altındaki sesi (fan, klavye uğultusu) susturan gürültü kapısı. Histerezis, bekleme süresi ve
/// yumuşak açılma/kapanma rampası sayesinde konuşma sırasında "tırtıklanmaz".
/// </summary>
public sealed class NoiseGateSampleProvider : ISampleProvider
{
    private const double HysteresisDb = 6.0;
    private const double AttackMs = 2.0;
    private const double ReleaseMs = 80.0;
    private const double HoldMs = 50.0;

    private readonly ISampleProvider _source;
    private readonly int _channels;
    private readonly float _attackStep;
    private readonly float _releaseStep;
    private readonly int _holdFrames;
    private float _openLevel;
    private float _closeLevel;
    private bool _open;
    private int _holdRemaining;
    private float _gain;

    public NoiseGateSampleProvider(ISampleProvider source, double thresholdDb)
    {
        if (thresholdDb < -90.0 || thresholdDb > 0.0)
            throw new ArgumentOutOfRangeException(nameof(thresholdDb), "Noise gate eşik değeri -90 dB ile 0 dB arasında olmalıdır.");

        _source = source;
        _channels = source.WaveFormat.Channels;
        int rate = source.WaveFormat.SampleRate;
        _attackStep = (float)(1000.0 / (AttackMs * rate));
        _releaseStep = (float)(1000.0 / (ReleaseMs * rate));
        _holdFrames = (int)(HoldMs * rate / 1000.0);
        _openLevel = AudioFormats.DbToLinear(thresholdDb);
        _closeLevel = AudioFormats.DbToLinear(thresholdDb - HysteresisDb);
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    /// <summary>Kapının o anki kazancı (0 = kapalı, 1 = açık).</summary>
    public float CurrentGain => _gain;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        for (int i = offset; i < offset + read; i += _channels)
        {
            float level = 0f;
            for (int c = 0; c < _channels; c++)
                level = Math.Max(level, Math.Abs(buffer[i + c]));

            if (level >= _openLevel || (_open && level >= _closeLevel))
            {
                _open = true;
                _holdRemaining = _holdFrames;
            }
            else if (_holdRemaining > 0)
            {
                _holdRemaining--;
            }
            else
            {
                _open = false;
            }

            _gain = _open ? Math.Min(1f, _gain + _attackStep) : Math.Max(0f, _gain - _releaseStep);
            for (int c = 0; c < _channels; c++)
                buffer[i + c] *= _gain;
        }

        return read;
    }
}
