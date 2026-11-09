namespace MicBridge.Business.Audio;

using NAudio.Wave;

/// <summary>
/// Dalga formu şeridi için sesin kaba tepe özeti: dosya eşit parçalara bölünür, her parçanın en yüksek
/// mutlak örneği 0..1 aralığına normalize edilir. Dosyanın özgün örnekleme hızı da raporlanır.
/// </summary>
public sealed record AudioPeakSummary(float[] Peaks, int SampleRate)
{
    /// <summary>Dosyayı baştan sona okur; arayüz iş parçacığı dışında çağrılmalıdır.</summary>
    public static AudioPeakSummary Read(string path, int buckets)
    {
        if (buckets <= 0) throw new ArgumentOutOfRangeException(nameof(buckets));
        try
        {
            using var reader = new AudioFileReader(path);
            long totalSamples = Math.Max(1, reader.Length / (reader.WaveFormat.BitsPerSample / 8));
            long perBucket = Math.Max(1, (totalSamples + buckets - 1) / buckets);

            var peaks = new float[buckets];
            var buffer = new float[reader.WaveFormat.SampleRate * reader.WaveFormat.Channels];
            long index = 0;
            int read;
            while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                for (int i = 0; i < read; i++, index++)
                {
                    int bucket = (int)Math.Min(buckets - 1, index / perBucket);
                    float value = Math.Abs(buffer[i]);
                    if (value > peaks[bucket]) peaks[bucket] = value;
                }
            }

            float max = peaks.Max();
            if (max > 0f)
                for (int i = 0; i < peaks.Length; i++) peaks[i] /= max;

            return new AudioPeakSummary(peaks, reader.WaveFormat.SampleRate);
        }
        catch (Exception ex)
        {
            throw new AudioDecodeException(path, $"Ses dosyası okunamadı: {Path.GetFileName(path)}", ex);
        }
    }
}
