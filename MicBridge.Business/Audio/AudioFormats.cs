namespace MicBridge.Business.Audio;

using NAudio.Wave;
using NAudio.Wave.SampleProviders;

/// <summary>
/// Ses motorunun tek ortak formatı (48 kHz, IEEE float, stereo) ve format dönüştürme yardımcıları.
/// </summary>
public static class AudioFormats
{
    public const int SampleRate = 48000;
    public const int Channels = 2;

    public static WaveFormat Shared { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels);

    public static float DbToLinear(double db) => (float)Math.Pow(10.0, db / 20.0);

    /// <summary>
    /// Herhangi bir float kaynağı ortak formata (48 kHz stereo) çevirir.
    /// </summary>
    public static ISampleProvider ToShared(ISampleProvider source)
    {
        if (source.WaveFormat.Channels > 2)
        {
            // shortcut: extra channels (e.g. 5.1 centre) are dropped, front L/R kept; upgrade to a real downmix if needed.
            source = new MultiplexingSampleProvider(new[] { source }, 2);
        }

        if (source.WaveFormat.SampleRate != SampleRate)
            source = new WdlResamplingSampleProvider(source, SampleRate);

        if (source.WaveFormat.Channels == 1)
            source = new MonoToStereoSampleProvider(source);

        return source;
    }
}
