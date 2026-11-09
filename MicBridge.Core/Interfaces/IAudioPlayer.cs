namespace MicBridge.Core.Interfaces;

/// <summary>
/// Çok biçimlilik (polymorphism) gösterimi için ses oynatıcı temel arayüzü.
/// Farklı oynatıcı implementasyonlarının aynı sözleşme ile çalışmasını sağlar.
/// </summary>
public interface IAudioPlayer
{
    string Name { get; }
    void Play();
    void Stop();
    bool IsPlaying { get; }
}
