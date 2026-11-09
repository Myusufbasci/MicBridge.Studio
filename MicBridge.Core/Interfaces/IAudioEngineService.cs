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

    /// <summary>Favori slotun çalınan sesinde geçen süre; çalmıyorsa sıfır.</summary>
    TimeSpan GetSlotPosition(int slotNumber);

    /// <summary>Mikrofon kazancı (0.0 - 1.0); ducking ve susturma bunun üzerine uygulanır.</summary>
    float MicrophoneVolume { get; set; }

    /// <summary>
    /// Kütüphanedeki bir sesi favoriye atamadan hemen çalar. Farklı sesler aynı anda çalabilir; aynı ses yeniden
    /// çalınırsa baştan başlar. Favorilerle aynı mikser, ducking ve limiter yolundan geçer; <see cref="StopAll"/> durdurur.
    /// Dosya çağıran iş parçacığında çözülür; arayüzden çağrılırken arka plana alınmalıdır.
    /// </summary>
    void PlayTrack(AudioTrack track);
    void StopTrack(int audioTrackId);
    bool IsTrackPlaying(int audioTrackId);

    event EventHandler<int>? SlotStopped;

    /// <summary>
    /// Aygıt hatalarını (çıkış/mikrofon açılamadı, aygıt çıkarıldı) Türkçe mesajla bildirir.
    /// </summary>
    event EventHandler<string>? EngineError;
}
