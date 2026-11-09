namespace MicBridge.Business.Audio;

using NAudio.Dsp;
using NAudio.Wave;

/// <summary>
/// Kanal başına üç bantlı ekolayzır: düşük raf (~200 Hz), orta tepe (~1 kHz), yüksek raf (~4 kHz).
/// </summary>
public sealed class ThreeBandEqSampleProvider : ISampleProvider
{
    public const float LowFrequency = 200f;
    public const float MidFrequency = 1000f;
    public const float HighFrequency = 4000f;

    // Keeps IIR state out of the denormal range after the gate outputs exact silence (denormals stall the CPU).
    private const float AntiDenormal = 1e-20f;

    private readonly ISampleProvider _source;
    private readonly int _channels;
    private readonly BiQuadFilter[,] _filters;

    public ThreeBandEqSampleProvider(ISampleProvider source, double lowGainDb, double midGainDb, double highGainDb)
    {
        _source = source;
        _channels = source.WaveFormat.Channels;
        float rate = source.WaveFormat.SampleRate;
        _filters = new BiQuadFilter[_channels, 3];
        for (int c = 0; c < _channels; c++)
        {
            _filters[c, 0] = BiQuadFilter.LowShelf(rate, LowFrequency, 1f, (float)lowGainDb);
            _filters[c, 1] = BiQuadFilter.PeakingEQ(rate, MidFrequency, 1f, (float)midGainDb);
            _filters[c, 2] = BiQuadFilter.HighShelf(rate, HighFrequency, 1f, (float)highGainDb);
        }
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _source.Read(buffer, offset, count);
        for (int i = 0; i < read; i++)
        {
            int c = i % _channels;
            float x = buffer[offset + i] + AntiDenormal;
            x = _filters[c, 0].Transform(x);
            x = _filters[c, 1].Transform(x);
            buffer[offset + i] = _filters[c, 2].Transform(x);
        }

        return read;
    }
}
