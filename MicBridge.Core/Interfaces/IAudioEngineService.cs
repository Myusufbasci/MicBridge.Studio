using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Contract for the NAudio-powered soundboard playback, microphone monitoring,
/// DSP preset application, ducking, and virtual audio cable routing engine.
/// </summary>
public interface IAudioEngineService : IDisposable
{
    IReadOnlyList<AudioDeviceDto> GetInputDevices();
    IReadOnlyList<AudioDeviceDto> GetOutputDevices();

    AudioDeviceDto? SelectedInputDevice { get; }
    AudioDeviceDto? SelectedOutputDevice { get; }

    void SelectInputDevice(string deviceId);
    void SelectOutputDevice(string deviceId);

    Task PlaySlotAsync(SoundboardSlot slot, CancellationToken cancellationToken = default);
    Task PlaySlotAsync(
        int slotNumber,
        string filePath,
        float volume = 1.0f,
        bool loop = false,
        bool triggersDucking = false,
        CancellationToken cancellationToken = default);

    void StopSlot(int slotNumber);
    void StopAll();

    Task PreviewFileAsync(string filePath, float volume = 1.0f, CancellationToken cancellationToken = default);
    void StopPreview();

    bool IsSlotPlaying(int slotNumber);
    void SetSlotVolume(int slotNumber, float volume);

    float MasterVolume { get; set; }
    float MicGain { get; set; }
    bool IsMicMuted { get; set; }
    bool AreEffectsEnabled { get; set; }
    float DuckingAmount { get; set; }
    bool IsVirtualCableActive { get; }
    bool IsMonitoring { get; }
    VoicePreset? ActivePreset { get; }

    void ApplyVoicePreset(VoicePreset preset);
    void StartMonitoring();
    void StopMonitoring();

    event EventHandler<AudioMeterReadingDto>? MeterUpdated;
    event EventHandler<SlotPlaybackStateDto>? SlotStateChanged;
    event EventHandler<SlotPlaybackStateDto>? SlotProgressChanged;
}
