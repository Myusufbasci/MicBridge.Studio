namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;

/// <summary>
/// NAudio masaüstü ses motoru, sanal ses kablosu yönlendirme ve soundboard mikser servis arayüzü.
/// </summary>
public interface IAudioEngineService : IDisposable
{
    void PlaySlot(int slotNumber);
    void StopSlot(int slotNumber);
    void StopAll();
    void SetMasterVolume(float volume);
    float GetInputMeter();
    float GetOutputMeter();

    void LoadSlot(SoundboardSlot slot);
    bool IsSlotPlaying(int slotNumber);
    IReadOnlyList<AudioDeviceInfo> GetOutputDevices();
    IReadOnlyList<AudioDeviceInfo> GetInputDevices();
    void SelectOutputDevice(string id);
    void SelectInputDevice(string? id);

    /// <summary>Seçili çıkış aygıtı açık ve sesi çekiyorsa true; açılamadıysa false.</summary>
    bool IsOutputActive { get; }

    bool MicrophoneMuted { get; set; }
    float DuckingAmount { get; set; }
    void ApplyVoicePreset(VoicePreset? preset);

    /// <summary>
    /// Kütüphanedeki bir sesi slota atamadan, geçici bir ses (preview) olarak hemen çalar. Önceki önizleme kesilir.
    /// Dosya çağıran iş parçacığında çözülür; arayüzden çağrılırken arka plana alınmalıdır.
    /// </summary>
    void PlayPreview(AudioTrack track);
    void StopPreview();
    bool IsPreviewPlaying { get; }

    event EventHandler<int>? SlotStopped;

    /// <summary>
    /// Aygıt hatalarını (çıkış/mikrofon açılamadı, aygıt çıkarıldı) Türkçe mesajla bildirir.
    /// </summary>
    event EventHandler<string>? EngineError;
}
