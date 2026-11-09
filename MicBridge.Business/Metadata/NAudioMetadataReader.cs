using MicBridge.Core.Interfaces;
using NAudio.Wave;

namespace MicBridge.Business.Metadata;

/// <summary>NAudio ile ses dosyası süresini okur.</summary>
public class NAudioMetadataReader : IAudioMetadataReader
{
    public TimeSpan GetDuration(string path)
    {
        using var reader = new AudioFileReader(path);
        return reader.TotalTime;
    }
}
