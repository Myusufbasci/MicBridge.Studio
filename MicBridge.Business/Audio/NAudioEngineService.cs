using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MicBridge.Business.Audio;

/// <summary>
/// NAudio-powered real-time soundboard mixer, microphone monitoring + DSP chain,
/// virtual audio cable router, and 25Hz telemetry publisher.
/// Gracefully degrades on headless machines without audio hardware.
/// </summary>
public sealed class NAudioEngineService : IAudioEngineService
{
    private const int MixerSampleRate = SlotVoiceHandle.TargetSampleRate;
    private const int MixerChannels = SlotVoiceHandle.TargetChannels;
    private const int PreviewSlotKey = 0;
    private const int TelemetryIntervalMs = 40; // ~25 Hz

    private static readonly string[] VirtualCableKeywords =
    {
        "VB-Audio",
        "CABLE",
        "Virtual",
        "VoiceMeeter"
    };

    private static readonly WaveFormat MixerWaveFormat =
        WaveFormat.CreateIeeeFloatWaveFormat(MixerSampleRate, MixerChannels);

    private readonly object _engineLock = new();
    private readonly ConcurrentDictionary<int, SlotVoiceHandle> _activeSlots = new();

    private readonly MixingSampleProvider _mixer;
    private readonly VolumeSampleProvider _masterVolumeProvider;
    private readonly MeteringSampleProvider _outputMeter;
    private readonly Timer _telemetryTimer;

    private IWavePlayer? _outputPlayer;
    private WaveInEvent? _micCapture;
    private BufferedWaveProvider? _micBuffer;
    private MeteringSampleProvider? _inputMeter;
    private StudioDspSampleProvider? _micDsp;
    private ISampleProvider? _micMixerInput;

    private AudioDeviceDto? _selectedInputDevice;
    private AudioDeviceDto? _selectedOutputDevice;
    private VoicePreset? _activePreset;

    private float _masterVolume = 1.0f;
    private float _micGain = 1.0f;
    private bool _isMicMuted;
    private bool _areEffectsEnabled = true;
    private float _duckingAmount = 0.60f;
    private volatile bool _isMonitoring;
    private volatile bool _disposed;

    public NAudioEngineService()
    {
        _mixer = new MixingSampleProvider(MixerWaveFormat)
        {
            ReadFully = true
        };

        _masterVolumeProvider = new VolumeSampleProvider(_mixer)
        {
            Volume = _masterVolume
        };

        _outputMeter = new MeteringSampleProvider(_masterVolumeProvider);

        // Pre-select default devices if available (never throws on headless hosts)
        try
        {
            var inputs = GetInputDevices();
            _selectedInputDevice = inputs.FirstOrDefault(d => d.IsDefault) ?? inputs.FirstOrDefault();

            var outputs = GetOutputDevices();
            _selectedOutputDevice = outputs.FirstOrDefault(d => d.IsDefault) ?? outputs.FirstOrDefault();
        }
        catch
        {
            // Headless environment without audio devices.
        }

        _telemetryTimer = new Timer(OnTelemetryTick, null, TelemetryIntervalMs, TelemetryIntervalMs);
    }

    public AudioDeviceDto? SelectedInputDevice => _selectedInputDevice;

    public AudioDeviceDto? SelectedOutputDevice => _selectedOutputDevice;

    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f || value > 1.0f)
            {
                throw new InvalidAudioVolumeException(value);
            }

            _masterVolume = value;
            _masterVolumeProvider.Volume = value;
        }
    }

    public float MicGain
    {
        get => _micGain;
        set
        {
            _micGain = Math.Clamp(value, 0.0f, 2.5f);
            if (_micDsp is not null)
            {
                _micDsp.MicGain = _micGain;
            }
        }
    }

    public bool IsMicMuted
    {
        get => _isMicMuted;
        set
        {
            _isMicMuted = value;
            if (_micDsp is not null)
            {
                _micDsp.IsMicMuted = value;
            }
        }
    }

    public bool AreEffectsEnabled
    {
        get => _areEffectsEnabled;
        set
        {
            _areEffectsEnabled = value;
            if (_micDsp is not null)
            {
                _micDsp.AreEffectsEnabled = value;
            }
        }
    }

    public float DuckingAmount
    {
        get => _duckingAmount;
        set
        {
            _duckingAmount = Math.Clamp(value, 0.0f, 0.95f);
            if (_micDsp is not null)
            {
                _micDsp.DuckingAmount = _duckingAmount;
            }
        }
    }

    public bool IsVirtualCableActive => _selectedOutputDevice?.IsVirtualCable ?? false;

    public bool IsMonitoring => _isMonitoring;

    public VoicePreset? ActivePreset => _activePreset;

    public event EventHandler<AudioMeterReadingDto>? MeterUpdated;
    public event EventHandler<SlotPlaybackStateDto>? SlotStateChanged;
    public event EventHandler<SlotPlaybackStateDto>? SlotProgressChanged;

    public IReadOnlyList<AudioDeviceDto> GetInputDevices()
    {
        var devices = new List<AudioDeviceDto>();

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            string? defaultId = null;
            try
            {
                using var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
                defaultId = defaultDevice.ID;
            }
            catch
            {
                // No default capture device available.
            }

            var waveInNames = Enumerable.Range(0, WaveIn.DeviceCount)
                .Select(i => (Index: i, Name: WaveIn.GetCapabilities(i).ProductName ?? string.Empty))
                .ToList();

            var endpoints = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            foreach (var endpoint in endpoints)
            {
                using (endpoint)
                {
                    var name = endpoint.FriendlyName ?? "Unknown Input";
                    var matchedWaveIn = MatchWaveDeviceIndex(name, waveInNames);

                    devices.Add(new AudioDeviceDto
                    {
                        DeviceId = endpoint.ID,
                        Name = name,
                        IsInput = true,
                        IsDefault = string.Equals(endpoint.ID, defaultId, StringComparison.OrdinalIgnoreCase),
                        IsVirtualCable = IsVirtualCableName(name),
                        DeviceNumber = matchedWaveIn
                    });
                }
            }
        }
        catch
        {
            // Fall back to WaveIn enumeration
            try
            {
                for (var i = 0; i < WaveIn.DeviceCount; i++)
                {
                    var caps = WaveIn.GetCapabilities(i);
                    var name = caps.ProductName ?? $"Input #{i}";
                    devices.Add(new AudioDeviceDto
                    {
                        DeviceId = $"wavein:{i}",
                        Name = name,
                        IsInput = true,
                        IsDefault = i == 0,
                        IsVirtualCable = IsVirtualCableName(name),
                        DeviceNumber = i
                    });
                }
            }
            catch
            {
                // No audio capture devices available.
            }
        }

        return devices;
    }

    public IReadOnlyList<AudioDeviceDto> GetOutputDevices()
    {
        var devices = new List<AudioDeviceDto>();

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            string? defaultId = null;
            try
            {
                using var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                defaultId = defaultDevice.ID;
            }
            catch
            {
                // No default render device available.
            }

            var waveOutNames = Enumerable.Range(0, WaveOut.DeviceCount)
                .Select(i => (Index: i, Name: WaveOut.GetCapabilities(i).ProductName ?? string.Empty))
                .ToList();

            var endpoints = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            foreach (var endpoint in endpoints)
            {
                using (endpoint)
                {
                    var name = endpoint.FriendlyName ?? "Unknown Output";
                    var matchedWaveOut = MatchWaveDeviceIndex(name, waveOutNames);

                    devices.Add(new AudioDeviceDto
                    {
                        DeviceId = endpoint.ID,
                        Name = name,
                        IsInput = false,
                        IsDefault = string.Equals(endpoint.ID, defaultId, StringComparison.OrdinalIgnoreCase),
                        IsVirtualCable = IsVirtualCableName(name),
                        DeviceNumber = matchedWaveOut
                    });
                }
            }
        }
        catch
        {
            // Fall back to WaveOut enumeration
            try
            {
                for (var i = 0; i < WaveOut.DeviceCount; i++)
                {
                    var caps = WaveOut.GetCapabilities(i);
                    var name = caps.ProductName ?? $"Output #{i}";
                    devices.Add(new AudioDeviceDto
                    {
                        DeviceId = $"waveout:{i}",
                        Name = name,
                        IsInput = false,
                        IsDefault = i == 0,
                        IsVirtualCable = IsVirtualCableName(name),
                        DeviceNumber = i
                    });
                }
            }
            catch
            {
                // No audio output devices available.
            }
        }

        return devices;
    }

    public void SelectInputDevice(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return;
        }

        var device = GetInputDevices()
            .FirstOrDefault(d => string.Equals(d.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

        if (device is null)
        {
            return;
        }

        var wasMonitoring = _isMonitoring;
        if (wasMonitoring)
        {
            StopMonitoring();
        }

        _selectedInputDevice = device;

        if (wasMonitoring)
        {
            StartMonitoring();
        }
    }

    public void SelectOutputDevice(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return;
        }

        var device = GetOutputDevices()
            .FirstOrDefault(d => string.Equals(d.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));

        if (device is null)
        {
            return;
        }

        lock (_engineLock)
        {
            _selectedOutputDevice = device;
            DisposeOutputPlayerLocked();
            EnsureOutputPlayerStartedLocked();
        }
    }

    public Task PlaySlotAsync(SoundboardSlot slot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (!slot.IsAssigned || slot.AudioTrack is null)
        {
            throw new EntityValidationException(
                nameof(SoundboardSlot),
                nameof(SoundboardSlot.AudioTrackId),
                $"Slot #{slot.SlotNumber} has no assigned audio track.");
        }

        return PlaySlotAsync(
            slot.SlotNumber,
            slot.AudioTrack.FilePath,
            slot.Volume,
            slot.Loop,
            slot.TriggersDucking,
            cancellationToken);
    }

    public Task PlaySlotAsync(
        int slotNumber,
        string filePath,
        float volume = 1.0f,
        bool loop = false,
        bool triggersDucking = false,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        if (float.IsNaN(volume) || float.IsInfinity(volume) || volume < 0.0f || volume > 1.0f)
        {
            throw new InvalidAudioVolumeException(volume);
        }

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new AudioFileNotFoundException(filePath ?? string.Empty);
        }

        StopSlotInternal(slotNumber, raiseStoppedEvent: false);

        var handle = new SlotVoiceHandle(
            slotNumber,
            filePath,
            volume,
            loop,
            triggersDucking,
            OnSlotVoiceCompleted);

        lock (_engineLock)
        {
            EnsureOutputPlayerStartedLocked();
            _activeSlots[slotNumber] = handle;
            _mixer.AddMixerInput(handle.SampleProvider);
        }

        RaiseSlotStateChanged(handle.CreateStateSnapshot());
        return Task.CompletedTask;
    }

    public void StopSlot(int slotNumber)
    {
        StopSlotInternal(slotNumber, raiseStoppedEvent: true);
    }

    public void StopAll()
    {
        var slotKeys = _activeSlots.Keys.ToList();
        foreach (var key in slotKeys)
        {
            StopSlotInternal(key, raiseStoppedEvent: key != PreviewSlotKey);
        }
    }

    public Task PreviewFileAsync(string filePath, float volume = 1.0f, CancellationToken cancellationToken = default)
    {
        return PlaySlotAsync(PreviewSlotKey, filePath, volume, loop: false, triggersDucking: false, cancellationToken);
    }

    public void StopPreview()
    {
        StopSlotInternal(PreviewSlotKey, raiseStoppedEvent: false);
    }

    public bool IsSlotPlaying(int slotNumber)
    {
        return _activeSlots.TryGetValue(slotNumber, out var handle) && handle.IsPlaying;
    }

    public void SetSlotVolume(int slotNumber, float volume)
    {
        if (float.IsNaN(volume) || float.IsInfinity(volume) || volume < 0.0f || volume > 1.0f)
        {
            throw new InvalidAudioVolumeException(volume);
        }

        if (_activeSlots.TryGetValue(slotNumber, out var handle))
        {
            handle.Volume = volume;
        }
    }

    public void ApplyVoicePreset(VoicePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        _activePreset = preset;
        _micDsp?.ApplyPreset(preset);
    }

    public void StartMonitoring()
    {
        ThrowIfDisposed();

        lock (_engineLock)
        {
            if (_isMonitoring)
            {
                return;
            }

            try
            {
                if (WaveIn.DeviceCount <= 0)
                {
                    return;
                }

                EnsureOutputPlayerStartedLocked();

                var deviceIndex = _selectedInputDevice?.DeviceNumber ?? 0;
                if (deviceIndex < 0 || deviceIndex >= WaveIn.DeviceCount)
                {
                    deviceIndex = 0;
                }

                var captureFormat = new WaveFormat(MixerSampleRate, 16, 1);
                var waveIn = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = captureFormat,
                    BufferMilliseconds = 30,
                    NumberOfBuffers = 3
                };

                var buffered = new BufferedWaveProvider(captureFormat)
                {
                    DiscardOnBufferOverflow = true,
                    ReadFully = true,
                    BufferDuration = TimeSpan.FromMilliseconds(250)
                };

                waveIn.DataAvailable += (_, args) =>
                {
                    buffered.AddSamples(args.Buffer, 0, args.BytesRecorded);
                };

                ISampleProvider micPipeline = buffered.ToSampleProvider();
                if (micPipeline.WaveFormat.Channels == 1)
                {
                    micPipeline = new MonoToStereoSampleProvider(micPipeline);
                }

                if (micPipeline.WaveFormat.SampleRate != MixerSampleRate)
                {
                    micPipeline = new WdlResamplingSampleProvider(micPipeline, MixerSampleRate);
                }

                var inputMeter = new MeteringSampleProvider(micPipeline);
                var dsp = new StudioDspSampleProvider(inputMeter, IsAnyDuckingSlotPlaying)
                {
                    AreEffectsEnabled = _areEffectsEnabled,
                    IsMicMuted = _isMicMuted,
                    MicGain = _micGain,
                    DuckingAmount = _duckingAmount
                };

                if (_activePreset is not null)
                {
                    dsp.ApplyPreset(_activePreset);
                }

                _micCapture = waveIn;
                _micBuffer = buffered;
                _inputMeter = inputMeter;
                _micDsp = dsp;
                _micMixerInput = dsp;

                _mixer.AddMixerInput(_micMixerInput);
                waveIn.StartRecording();
                _isMonitoring = true;
            }
            catch
            {
                // Graceful degradation on systems without an accessible capture device.
                CleanupMonitoringLocked();
            }
        }
    }

    public void StopMonitoring()
    {
        lock (_engineLock)
        {
            CleanupMonitoringLocked();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            _telemetryTimer.Dispose();
        }
        catch
        {
            // Ignore timer disposal race.
        }

        StopAll();

        lock (_engineLock)
        {
            CleanupMonitoringLocked();
            DisposeOutputPlayerLocked();
        }
    }

    private bool IsAnyDuckingSlotPlaying()
    {
        foreach (var pair in _activeSlots)
        {
            if (pair.Value.IsPlaying && pair.Value.TriggersDucking)
            {
                return true;
            }
        }

        return false;
    }

    private void EnsureOutputPlayerStartedLocked()
    {
        if (_outputPlayer is not null)
        {
            return;
        }

        try
        {
            // Prefer WASAPI shared mode when a specific MMDevice ID is selected (ideal for VB-Audio Virtual Cable)
            if (_selectedOutputDevice is not null &&
                !string.IsNullOrWhiteSpace(_selectedOutputDevice.DeviceId) &&
                !_selectedOutputDevice.DeviceId.StartsWith("waveout:", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var enumerator = new MMDeviceEnumerator();
                    var mmDevice = enumerator.GetDevice(_selectedOutputDevice.DeviceId);
                    var wasapiOut = new WasapiOut(mmDevice, AudioClientShareMode.Shared, useEventSync: true, latency: 50);
                    wasapiOut.Init(_outputMeter);
                    wasapiOut.Play();
                    _outputPlayer = wasapiOut;
                    return;
                }
                catch
                {
                    // Fallback to WaveOutEvent below.
                }
            }

            if (WaveOut.DeviceCount <= 0)
            {
                return;
            }

            var waveOutIndex = _selectedOutputDevice?.DeviceNumber ?? -1;
            if (waveOutIndex < -1 || waveOutIndex >= WaveOut.DeviceCount)
            {
                waveOutIndex = -1;
            }

            var waveOut = new WaveOutEvent
            {
                DeviceNumber = waveOutIndex,
                DesiredLatency = 80
            };

            waveOut.Init(_outputMeter);
            waveOut.Play();
            _outputPlayer = waveOut;
        }
        catch
        {
            // Headless environment or unavailable output device; engine remains safe and non-throwing.
            DisposeOutputPlayerLocked();
        }
    }

    private void DisposeOutputPlayerLocked()
    {
        if (_outputPlayer is null)
        {
            return;
        }

        try
        {
            _outputPlayer.Stop();
            _outputPlayer.Dispose();
        }
        catch
        {
            // Ignore audio driver cleanup failures.
        }
        finally
        {
            _outputPlayer = null;
        }
    }

    private void CleanupMonitoringLocked()
    {
        _isMonitoring = false;

        if (_micCapture is not null)
        {
            try
            {
                _micCapture.StopRecording();
                _micCapture.Dispose();
            }
            catch
            {
                // Ignore capture cleanup errors.
            }

            _micCapture = null;
        }

        if (_micMixerInput is not null)
        {
            try
            {
                _mixer.RemoveMixerInput(_micMixerInput);
            }
            catch
            {
                // Ignore removal race.
            }

            _micMixerInput = null;
        }

        _inputMeter?.Reset();
        _inputMeter = null;
        _micDsp = null;
        _micBuffer = null;
    }

    private void StopSlotInternal(int slotNumber, bool raiseStoppedEvent)
    {
        if (!_activeSlots.TryRemove(slotNumber, out var handle))
        {
            return;
        }

        var duration = handle.DurationSeconds;
        var isLooping = handle.IsLooping;

        lock (_engineLock)
        {
            try
            {
                _mixer.RemoveMixerInput(handle.SampleProvider);
            }
            catch
            {
                // Ignore if already removed.
            }
        }

        handle.Stop();
        handle.Dispose();

        if (raiseStoppedEvent && slotNumber != PreviewSlotKey)
        {
            RaiseSlotStateChanged(new SlotPlaybackStateDto
            {
                SlotNumber = slotNumber,
                IsPlaying = false,
                IsLooping = isLooping,
                PositionSeconds = 0.0,
                DurationSeconds = duration
            });
        }
    }

    private void OnSlotVoiceCompleted(SlotVoiceHandle completedHandle)
    {
        // Only remove if this exact handle is still the active voice for the slot
        if (_activeSlots.TryGetValue(completedHandle.SlotNumber, out var current) &&
            ReferenceEquals(current, completedHandle))
        {
            _activeSlots.TryRemove(completedHandle.SlotNumber, out _);
        }

        var slotNumber = completedHandle.SlotNumber;
        var duration = completedHandle.DurationSeconds;

        // Dispose off the audio callback thread to prevent any deadlock
        ThreadPool.QueueUserWorkItem(_ =>
        {
            completedHandle.Dispose();

            if (slotNumber != PreviewSlotKey)
            {
                RaiseSlotStateChanged(new SlotPlaybackStateDto
                {
                    SlotNumber = slotNumber,
                    IsPlaying = false,
                    IsLooping = false,
                    PositionSeconds = duration,
                    DurationSeconds = duration
                });
            }
        });
    }

    private void OnTelemetryTick(object? state)
    {
        if (_disposed)
        {
            return;
        }

        var meterHandler = MeterUpdated;
        if (meterHandler is not null)
        {
            var reading = new AudioMeterReadingDto
            {
                InputPeak = _inputMeter?.Peak ?? 0f,
                InputRms = _inputMeter?.Rms ?? 0f,
                OutputPeak = _outputMeter.Peak,
                OutputRms = _outputMeter.Rms,
                IsDuckingActive = _micDsp?.IsDuckingActive ?? IsAnyDuckingSlotPlaying(),
                IsClipping = (_inputMeter?.IsClipping ?? false) || _outputMeter.IsClipping,
                TimestampUtc = DateTime.UtcNow
            };

            try
            {
                meterHandler.Invoke(this, reading);
            }
            catch
            {
                // Never allow UI subscriber exceptions to crash background timer.
            }
        }

        var progressHandler = SlotProgressChanged;
        if (progressHandler is not null && !_activeSlots.IsEmpty)
        {
            foreach (var pair in _activeSlots)
            {
                if (pair.Key == PreviewSlotKey)
                {
                    continue;
                }

                var handle = pair.Value;
                if (!handle.IsPlaying)
                {
                    continue;
                }

                try
                {
                    progressHandler.Invoke(this, handle.CreateStateSnapshot());
                }
                catch
                {
                    // Ignore subscriber exceptions.
                }
            }
        }
    }

    private void RaiseSlotStateChanged(SlotPlaybackStateDto snapshot)
    {
        try
        {
            SlotStateChanged?.Invoke(this, snapshot);
        }
        catch
        {
            // Ignore subscriber exceptions.
        }
    }

    private static bool IsVirtualCableName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        return VirtualCableKeywords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private static int MatchWaveDeviceIndex(string mmDeviceName, IReadOnlyList<(int Index, string Name)> waveDevices)
    {
        if (waveDevices.Count == 0 || string.IsNullOrWhiteSpace(mmDeviceName))
        {
            return -1;
        }

        // WinMM ProductName is truncated to 31 characters
        var prefix = mmDeviceName.Length > 31 ? mmDeviceName[..31] : mmDeviceName;
        var exact = waveDevices.FirstOrDefault(w =>
            string.Equals(w.Name, prefix, StringComparison.OrdinalIgnoreCase) ||
            mmDeviceName.StartsWith(w.Name, StringComparison.OrdinalIgnoreCase));

        return string.IsNullOrEmpty(exact.Name) ? -1 : exact.Index;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(NAudioEngineService));
        }
    }
}
