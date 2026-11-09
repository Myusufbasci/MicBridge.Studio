namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Ses yolundan geçen tepe seviyesini (0..1) ölçer. Ses iş parçacığı yalnızca yazar, arayüz okur;
/// her okuma değeri azaltır, böylece VU metre doğal biçimde düşer.
/// </summary>
public sealed class PeakMeterSampleProvider : ISampleProvider
{
    private const float DecayPerRead = 0.6f;

    private readonly ISampleProvider _source;
    private float _peak;

    public PeakMeterSampleProvider(ISampleProvider source)
    {
        _source = source;
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        float peak = 0f;
        for (int i = offset; i < offset + read; i++)
            peak = Math.Max(peak, Math.Abs(buffer[i]));

        peak = Math.Min(peak, 1f);
        float current;
        do
        {
            current = Volatile.Read(ref _peak);
            if (peak <= current)
                break;
        }
        while (Interlocked.CompareExchange(ref _peak, peak, current) != current);

        return read;
    }

    /// <summary>Son okumadan bu yana görülen tepe değerini döndürür ve saklanan değeri azaltır.</summary>
    public float ReadPeakAndDecay()
    {
        float current;
        do
        {
            current = Volatile.Read(ref _peak);
        }
        while (Interlocked.CompareExchange(ref _peak, current * DecayPerRead, current) != current);

        return current;
    }
}
