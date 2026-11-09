namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Mikrofon kazanç aşaması: susturma (mute) ve soundboard çalarken otomatik ses kısma (ducking).
/// Kazanç tıklama yapmasın diye doğrusal rampayla değişir (~20 ms kısma, ~300 ms geri açılma).
/// </summary>
public sealed class DuckingGainSampleProvider : ISampleProvider
{
    public const double AttackMs = 20.0;
    public const double ReleaseMs = 300.0;

    private readonly ISampleProvider _source;
    private readonly Func<bool> _duckingRequested;
    private readonly int _channels;
    private readonly float _attackStep;
    private readonly float _releaseStep;
    private volatile bool _muted;
    private float _duckingAmount = 0.5f;
    private float _volume = 1f;
    private float _gain = 1f;

    /// <param name="source">Kazancı uygulanacak kaynak.</param>
    /// <param name="duckingRequested">Ses bloğu başına bir kez çağrılır; kilitsiz ve hızlı olmalıdır.</param>
    public DuckingGainSampleProvider(ISampleProvider source, Func<bool> duckingRequested)
    {
        _source = source;
        _duckingRequested = duckingRequested;
        _channels = source.WaveFormat.Channels;
        int rate = source.WaveFormat.SampleRate;
        _attackStep = (float)(1000.0 / (AttackMs * rate));
        _releaseStep = (float)(1000.0 / (ReleaseMs * rate));
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public bool Muted
    {
        get => _muted;
        set => _muted = value;
    }

    /// <summary>Ducking sırasında kısılacak oran (0 = kısma yok, 1 = tamamen sessiz).</summary>
    public float DuckingAmount
    {
        get => Volatile.Read(ref _duckingAmount);
        set
        {
            if (float.IsNaN(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Ducking miktarı 0.0 ile 1.0 arasında olmalıdır.");

            Volatile.Write(ref _duckingAmount, value);
        }
    }

    /// <summary>Temel mikrofon kazancı (0..1); ducking ve susturma bunun üzerine uygulanır.</summary>
    public float Volume
    {
        get => Volatile.Read(ref _volume);
        set
        {
            if (float.IsNaN(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Mikrofon seviyesi 0.0 ile 1.0 arasında olmalıdır.");

            Volatile.Write(ref _volume, value);
        }
    }

    public float CurrentGain => _gain;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        float target = _muted ? 0f : Volume * (_duckingRequested() ? 1f - DuckingAmount : 1f);

        for (int i = offset; i < offset + read; i += _channels)
        {
            if (_gain > target)
                _gain = Math.Max(target, _gain - _attackStep);
            else if (_gain < target)
                _gain = Math.Min(target, _gain + _releaseStep);

            for (int c = 0; c < _channels; c++)
                buffer[i + c] *= _gain;
        }

        return read;
    }
}
