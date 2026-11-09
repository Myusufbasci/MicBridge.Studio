namespace MicBridge.Core.Interfaces;

/// <summary>
/// Ses dosyasının metaverisini okuyan arayüz. Testlerde sahte (fake) bir sınıfla değiştirilebilmesi için soyutlanmıştır.
/// </summary>
public interface IAudioMetadataReader
{
    /// <summary>Dosyanın toplam süresini döndürür. Dosya açılamazsa istisna fırlatır.</summary>
    TimeSpan GetDuration(string path);
}
