namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Belleğe bir kez çözülmüş, ortak formattaki (48 kHz stereo float) ses verisi.
/// </summary>
public sealed class CachedSound
{
    /// <summary>En fazla 10 dakika + küçük pay; daha uzun dosyalar belleği tüketmesin diye reddedilir.</summary>
    private const int MaxSamples = (600 + 5) * AudioFormats.SampleRate * AudioFormats.Channels;

    public string SourcePath { get; }
    public float[] AudioData { get; }
    public WaveFormat WaveFormat => AudioFormats.Shared;
    public double DurationSeconds => AudioData.Length / (double)(AudioFormats.SampleRate * AudioFormats.Channels);

    public CachedSound(float[] audioData, string sourcePath = "")
    {
        if (audioData.Length == 0 || audioData.Length % AudioFormats.Channels != 0)
            throw new ArgumentException("Ses verisi boş olmayan, tam stereo çerçevelerden oluşmalıdır.", nameof(audioData));

        AudioData = audioData;
        SourcePath = sourcePath;
    }

    /// <summary>
    /// Dosyayı çözer, ortak formata dönüştürür ve tamamını belleğe alır. Gerçek zamanlı yolun dışında çağrılmalıdır.
    /// </summary>
    public static CachedSound FromFile(string path)
    {
        try
        {
            using var reader = new AudioFileReader(path);
            var source = AudioFormats.ToShared(reader);

            double ratio = AudioFormats.SampleRate / (double)reader.WaveFormat.SampleRate;
            long estimate = (long)(reader.Length / reader.WaveFormat.BlockAlign * ratio) * AudioFormats.Channels;
            var data = new List<float>((int)Math.Clamp(estimate + 4096, 0, MaxSamples));

            var buffer = new float[AudioFormats.SampleRate * AudioFormats.Channels];
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (data.Count + read > MaxSamples)
                    throw new AudioDecodeException(path, $"Ses dosyası 10 dakikadan uzun olamaz: {path}");

                data.AddRange(new ArraySegment<float>(buffer, 0, read));
            }

            if (data.Count == 0)
                throw new AudioDecodeException(path, $"Ses dosyası boş: {path}");

            return new CachedSound(data.ToArray(), path);
        }
        catch (AudioDecodeException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AudioDecodeException(path, $"Ses dosyası okunamadı veya biçimi desteklenmiyor: {Path.GetFileName(path)}", ex);
        }
    }
}
