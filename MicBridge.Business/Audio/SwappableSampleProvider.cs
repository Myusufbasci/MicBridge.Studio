namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Kaynağı çalışma anında güvenle değiştirilebilen düğüm. Kaynak yoksa sessizlik üretir; her zaman istenen
/// sayıda örnek döndürür, böylece mikser girişi asla düşmez.
/// </summary>
public sealed class SwappableSampleProvider : ISampleProvider
{
    private volatile ISampleProvider? _source;

    public SwappableSampleProvider(WaveFormat waveFormat, ISampleProvider? source = null)
    {
        WaveFormat = waveFormat;
        Source = source;
    }

    public WaveFormat WaveFormat { get; }

    public ISampleProvider? Source
    {
        get => _source;
        set
        {
            if (value != null && !value.WaveFormat.Equals(WaveFormat))
                throw new ArgumentException("Kaynak formatı düğüm formatıyla aynı olmalıdır.", nameof(value));

            _source = value;
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var source = _source; // read the reference once per block: the swap takes effect on the next block
        int read = source?.Read(buffer, offset, count) ?? 0;
        if (read < count)
            Array.Clear(buffer, offset + read, count - read);

        return count;
    }
}
