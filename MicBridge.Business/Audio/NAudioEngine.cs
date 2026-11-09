namespace MicBridge.Business.Audio;

using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

/// <summary>
/// NAudio tabanlı ses motoru. Sinyal yolu (tek ortak format: 48 kHz, float, stereo):
/// mikrofon -> ses efekti zinciri (gate, EQ, pitch) -> ducking/mute kazancı -> giriş metresi -> mikser
/// (+ 3 favori slot ve kütüphaneden anlık çalınan sesler) -> master ses -> limiter -> çıkış metresi -> WASAPI çıkış (sanal ses kablosu).
/// Olaylar (SlotStopped, EngineError) ses iş parçacığı dışında tetiklenir; arayüz kendi iş parçacığına aktarmalıdır.
/// </summary>
public sealed class NAudioEngine : IAudioEngineService
{
    public const int SlotCount = SoundboardSlot.MaxSlotNumber;
    /// <summary>Kütüphaneden aynı anda çalabilecek en fazla ses; dolunca en eski ses yer açar.</summary>
    public const int MaxTrackVoices = 16;
    private const int OutputLatencyMs = 50;
    private const int VoiceMonitorIntervalMs = 30;
    private const int PitchFftSize = 2048;
    private const long PitchOversampling = 4;
    private static readonly string[] VirtualCableMarkers = { "CABLE", "VB-Audio", "Virtual", "VoiceMeeter" };

    private readonly SwappableSampleProvider _microphoneInput;
    private readonly SwappableSampleProvider _voiceEffects;
    private readonly DuckingGainSampleProvider _microphoneGain;
    private readonly PeakMeterSampleProvider _inputMeter;
    private readonly MixingSampleProvider _mixer;
    private readonly RampedVolumeSampleProvider _master;
    private readonly PeakLimiterSampleProvider _limiter;
    private readonly PeakMeterSampleProvider _outputMeter;

    private readonly LoadedSlot?[] _slots = new LoadedSlot?[SlotCount + 1];
    private readonly SlotVoicePlayer?[] _voices = new SlotVoicePlayer?[SlotCount + 1];
    // Library voices played without a favourite. Finished entries stay as a small decoded-sound cache until reused.
    private readonly TrackVoice?[] _trackVoices = new TrackVoice?[MaxTrackVoices];
    private readonly object _trackLock = new();
    private long _trackOrder;
    private readonly object _deviceLock = new();
    private readonly object _errorLock = new();
    private readonly Timer _voiceMonitor;

    private MMDeviceEnumerator? _enumerator;
    private WasapiOut? _output;
    private IAudioPlayer? _microphone;
    private EventHandler<string>? _engineError;
    private string? _pendingError;
    private volatile bool _disposed;

    private sealed record LoadedSlot(CachedSound Sound, float Volume, bool Loop, bool TriggersDucking);
    private sealed record TrackVoice(int TrackId, SlotVoicePlayer Voice, CachedSound Sound, long Order);

    /// <param name="openDefaultOutput">false ise hiçbir ses aygıtı açılmaz (çevrimdışı testler için).</param>
    public NAudioEngine(bool openDefaultOutput = true)
    {
        var format = AudioFormats.Shared;
        _microphoneInput = new SwappableSampleProvider(format);
        _voiceEffects = new SwappableSampleProvider(format, _microphoneInput);
        _microphoneGain = new DuckingGainSampleProvider(_voiceEffects, IsDuckingRequested);
        _inputMeter = new PeakMeterSampleProvider(_microphoneGain);

        // ReadFully keeps silence flowing to the virtual cable while nothing plays.
        _mixer = new MixingSampleProvider(format) { ReadFully = true };
        _mixer.AddMixerInput(_inputMeter);
        _master = new RampedVolumeSampleProvider(_mixer);
        _limiter = new PeakLimiterSampleProvider(_master);
        _outputMeter = new PeakMeterSampleProvider(_limiter);

        _voiceMonitor = new Timer(MonitorVoices, null, VoiceMonitorIntervalMs, VoiceMonitorIntervalMs);

        if (openDefaultOutput)
            OpenOutput(null);
    }

    public event EventHandler<int>? SlotStopped;

    /// <summary>
    /// Abone olunmadan önce oluşan hata (örn. kurucuda varsayılan çıkış açılamadı) ilk aboneye iletilir.
    /// </summary>
    public event EventHandler<string>? EngineError
    {
        add
        {
            string? pending;
            lock (_errorLock)
            {
                _engineError += value;
                pending = _pendingError;
                _pendingError = null;
            }

            if (pending != null)
                value?.Invoke(this, pending);
        }
        remove
        {
            lock (_errorLock)
                _engineError -= value;
        }
    }

    public bool MicrophoneMuted
    {
        get => _microphoneGain.Muted;
        set => _microphoneGain.Muted = value;
    }

    public float MicrophoneVolume
    {
        get => _microphoneGain.Volume;
        set
        {
            if (float.IsNaN(value) || value < 0f || value > 1f)
                throw new InvalidAudioVolumeException(value);

            _microphoneGain.Volume = value;
        }
    }

    public float DuckingAmount
    {
        get => _microphoneGain.DuckingAmount;
        set
        {
            if (float.IsNaN(value) || value < 0f || value > 1f)
                throw new InvalidAudioVolumeException(value, "Ducking miktarı 0.0 ile 1.0 arasında olmalıdır.");

            _microphoneGain.DuckingAmount = value;
        }
    }

    public static bool IsVirtualCableName(string friendlyName) =>
        VirtualCableMarkers.Any(marker => friendlyName.Contains(marker, StringComparison.OrdinalIgnoreCase));

    public void LoadSlot(SoundboardSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ObjectDisposedException.ThrowIf(_disposed, this);
        int number = slot.SlotNumber;

        if (!slot.IsAssigned)
        {
            Volatile.Write(ref _slots[number], null);
            StopSlot(number);
            return;
        }

        string path = slot.AudioTrack?.FilePath
            ?? throw new ArgumentException("Slota atanmış ses parçasının bilgileri yüklenmemiş.", nameof(slot));

        if (!File.Exists(path))
            throw new AudioFileNotFoundException(path);

        var sound = FindCachedSound(path) ?? CachedSound.FromFile(path);
        Volatile.Write(ref _slots[number], new LoadedSlot(sound, slot.Volume, slot.Loop, slot.TriggersDucking));
    }

    public void PlaySlot(int slotNumber)
    {
        ValidateSlotNumber(slotNumber);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var loaded = Volatile.Read(ref _slots[slotNumber]);
        if (loaded == null)
            return;

        var voice = new SlotVoicePlayer(slotNumber, loaded.Sound, loaded.Volume, loaded.Loop, loaded.TriggersDucking);
        IAudioPlayer player = voice;
        player.Play();

        // Replaying restarts: the previous voice fades out and leaves the mixer by itself.
        IAudioPlayer? previous = Interlocked.Exchange(ref _voices[slotNumber], voice);
        previous?.Stop();
        _mixer.AddMixerInput(voice);
    }

    public void PlayTrack(AudioTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!File.Exists(track.FilePath))
            throw new AudioFileNotFoundException(track.FilePath);

        // Decoding happens outside the lock; only the cheap voice swap is serialised.
        var sound = FindCachedSound(track.FilePath) ?? CachedSound.FromFile(track.FilePath);
        // Library sounds duck the microphone like a favourite with ducking enabled.
        var voice = new SlotVoicePlayer(0, sound, 1f, false, triggersDucking: true);
        voice.Play();

        TrackVoice? previous;
        lock (_trackLock)
        {
            int index = PickTrackVoiceIndex(track.Id);
            previous = _trackVoices[index];
            Volatile.Write(ref _trackVoices[index], new TrackVoice(track.Id, voice, sound, ++_trackOrder));
        }

        IAudioPlayer? replaced = previous?.Voice;
        replaced?.Stop();
        _mixer.AddMixerInput(voice);
    }

    public void StopTrack(int audioTrackId)
    {
        for (int i = 0; i < MaxTrackVoices; i++)
        {
            var entry = Volatile.Read(ref _trackVoices[i]);
            if (entry?.TrackId == audioTrackId)
                entry.Voice.Stop();
        }
    }

    public bool IsTrackPlaying(int audioTrackId)
    {
        for (int i = 0; i < MaxTrackVoices; i++)
        {
            var entry = Volatile.Read(ref _trackVoices[i]);
            if (entry != null && entry.TrackId == audioTrackId && entry.Voice.IsPlaying)
                return true;
        }

        return false;
    }

    public TimeSpan GetSlotPosition(int slotNumber)
    {
        ValidateSlotNumber(slotNumber);
        var voice = Volatile.Read(ref _voices[slotNumber]);
        return voice is { IsPlaying: true } ? TimeSpan.FromSeconds(voice.PositionSeconds) : TimeSpan.Zero;
    }

    public void StopSlot(int slotNumber)
    {
        ValidateSlotNumber(slotNumber);
        IAudioPlayer? player = Volatile.Read(ref _voices[slotNumber]);
        player?.Stop();
    }

    public void StopAll()
    {
        for (int i = 1; i <= SlotCount; i++)
        {
            IAudioPlayer? player = Volatile.Read(ref _voices[i]);
            player?.Stop();
        }

        for (int i = 0; i < MaxTrackVoices; i++)
            Volatile.Read(ref _trackVoices[i])?.Voice.Stop();
    }

    public bool IsSlotPlaying(int slotNumber)
    {
        ValidateSlotNumber(slotNumber);
        return Volatile.Read(ref _voices[slotNumber])?.IsPlaying == true;
    }

    public void SetMasterVolume(float volume)
    {
        if (float.IsNaN(volume) || volume < 0f || volume > 1f)
            throw new InvalidAudioVolumeException(volume);

        _master.Volume = volume;
    }

    public float GetInputMeter() => _inputMeter.ReadPeakAndDecay();

    public float GetOutputMeter() => _outputMeter.ReadPeakAndDecay();

    public void ApplyVoicePreset(VoicePreset? preset)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ISampleProvider chain = _microphoneInput;
        if (preset != null)
        {
            chain = new NoiseGateSampleProvider(chain, preset.GateThresholdDb);
            chain = new ThreeBandEqSampleProvider(chain, preset.EqLowGainDb, preset.EqMidGainDb, preset.EqHighGainDb);
            if (preset.PitchShiftSemitones != 0)
            {
                // shortcut: NAudio's SMB pitch shifter allocates small arrays per block and adds ~43 ms (2048-point FFT)
                // of latency; fine for a soundboard voice effect, replace with a preallocated shifter if dropouts appear.
                float factor = (float)Math.Pow(2.0, preset.PitchShiftSemitones / 12.0);
                chain = new SmbPitchShiftingSampleProvider(chain, PitchFftSize, PitchOversampling, factor);
            }
        }

        // The new chain is fully built before one reference swap, so the audio thread never sees a half-built chain.
        _voiceEffects.Source = chain;
        _limiter.ThresholdDb = preset?.LimiterThresholdDb ?? PeakLimiterSampleProvider.DefaultThresholdDb;
    }

    public bool IsOutputActive => Volatile.Read(ref _output) != null;

    public IReadOnlyList<AudioDeviceInfo> GetOutputDevices() => ListDevices(DataFlow.Render);

    public IReadOnlyList<AudioDeviceInfo> GetInputDevices() => ListDevices(DataFlow.Capture);

    public void SelectOutputDevice(string id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        OpenOutput(string.IsNullOrWhiteSpace(id) ? null : id);
    }

    public void SelectInputDevice(string? id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (_deviceLock)
        {
            CloseMicrophone();
            if (string.IsNullOrWhiteSpace(id))
                return;

            MicrophonePassthroughPlayer? microphone = null;
            try
            {
                microphone = new MicrophonePassthroughPlayer(Enumerator.GetDevice(id));
                microphone.Error += (_, message) => RaiseError(message);
                microphone.Play();
                _microphoneInput.Source = microphone;
                _microphone = microphone;
            }
            catch (Exception ex)
            {
                microphone?.Dispose();
                RaiseError($"Mikrofon açılamadı. Aygıt bağlı ve başka bir uygulama tarafından özel modda kullanılmıyor olmalı. ({ex.Message})");
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _voiceMonitor.Dispose();
        lock (_deviceLock)
        {
            // Output first: once it stops pulling, nothing reads the graph while capture is torn down.
            CloseOutput();
            CloseMicrophone();
            _enumerator?.Dispose();
            _enumerator = null;
        }
    }

    private MMDeviceEnumerator Enumerator => _enumerator ??= new MMDeviceEnumerator();

    private void OpenOutput(string? id)
    {
        lock (_deviceLock)
        {
            // The old output must stop before the new one starts: two players must never pull the same graph.
            CloseOutput();
            WasapiOut? output = null;
            try
            {
                var device = id == null
                    ? Enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                    : Enumerator.GetDevice(id);
                output = new WasapiOut(device, AudioClientShareMode.Shared, true, OutputLatencyMs);
                output.PlaybackStopped += OnPlaybackStopped;
                output.Init(_outputMeter);
                output.Play();
                _output = output;
            }
            catch (Exception ex)
            {
                if (output != null)
                {
                    output.PlaybackStopped -= OnPlaybackStopped;
                    output.Dispose();
                }

                RaiseError($"Ses çıkış aygıtı açılamadı. Lütfen başka bir çıkış aygıtı seçin. ({ex.Message})");
            }
        }
    }

    private void CloseOutput()
    {
        if (_output == null)
            return;

        _output.PlaybackStopped -= OnPlaybackStopped;
        _output.Stop();
        _output.Dispose();
        _output = null;
    }

    private void CloseMicrophone()
    {
        _microphoneInput.Source = null;
        (_microphone as IDisposable)?.Dispose();
        _microphone = null;
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
            RaiseError("Ses çıkışı durdu. Aygıt çıkarılmış olabilir; lütfen çıkış aygıtını yeniden seçin.");
    }

    private IReadOnlyList<AudioDeviceInfo> ListDevices(DataFlow flow)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var result = new List<AudioDeviceInfo>();
        try
        {
            lock (_deviceLock)
            {
                foreach (var device in Enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
                {
                    using (device)
                        result.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, IsVirtualCableName(device.FriendlyName)));
                }
            }
        }
        catch (Exception ex)
        {
            RaiseError($"Ses aygıtları listelenemedi. ({ex.Message})");
        }

        return result;
    }

    private CachedSound? FindCachedSound(string path)
    {
        foreach (var loaded in _slots)
        {
            if (loaded != null && string.Equals(loaded.Sound.SourcePath, path, StringComparison.OrdinalIgnoreCase))
                return loaded.Sound;
        }

        for (int i = 0; i < MaxTrackVoices; i++)
        {
            var entry = Volatile.Read(ref _trackVoices[i]);
            if (entry != null && string.Equals(entry.Sound.SourcePath, path, StringComparison.OrdinalIgnoreCase))
                return entry.Sound;
        }

        return null;
    }

    // Same track first (restart), then an empty entry, then the oldest finished one, then the oldest still playing.
    private int PickTrackVoiceIndex(int trackId)
    {
        int empty = -1, oldestFinished = -1, oldest = -1;
        for (int i = 0; i < MaxTrackVoices; i++)
        {
            var entry = _trackVoices[i];
            if (entry == null)
            {
                if (empty < 0) empty = i;
                continue;
            }

            if (entry.TrackId == trackId)
                return i;
            if (!entry.Voice.IsPlaying && (oldestFinished < 0 || entry.Order < _trackVoices[oldestFinished]!.Order))
                oldestFinished = i;
            if (oldest < 0 || entry.Order < _trackVoices[oldest]!.Order)
                oldest = i;
        }

        return empty >= 0 ? empty : oldestFinished >= 0 ? oldestFinished : oldest;
    }

    // Runs on the audio thread once per block: lock-free and allocation-free.
    private bool IsDuckingRequested()
    {
        for (int i = 1; i <= SlotCount; i++)
        {
            var voice = Volatile.Read(ref _voices[i]);
            if (voice != null && voice.TriggersDucking && voice.IsPlaying)
                return true;
        }

        for (int i = 0; i < MaxTrackVoices; i++)
        {
            var entry = Volatile.Read(ref _trackVoices[i]);
            if (entry != null && entry.Voice.TriggersDucking && entry.Voice.IsPlaying)
                return true;
        }

        return false;
    }

    // Timer thread: finished voices are detected here so the audio thread never raises events.
    private void MonitorVoices(object? state)
    {
        for (int i = 1; i <= SlotCount; i++)
        {
            var voice = Volatile.Read(ref _voices[i]);
            if (voice == null || !voice.IsFinished || Interlocked.CompareExchange(ref _voices[i], null, voice) != voice)
                continue;

            try
            {
                SlotStopped?.Invoke(this, i);
            }
            catch (Exception)
            {
                // A faulty subscriber must not crash the process from a thread-pool thread.
            }
        }
    }

    private void RaiseError(string message)
    {
        EventHandler<string>? handler;
        lock (_errorLock)
        {
            handler = _engineError;
            if (handler == null)
                _pendingError = message;
        }

        handler?.Invoke(this, message);
    }

    private static void ValidateSlotNumber(int slotNumber)
    {
        if (slotNumber < 1 || slotNumber > SlotCount)
            throw new ArgumentOutOfRangeException(nameof(slotNumber), $"Favori numarası 1 ile {SlotCount} arasında olmalıdır.");
    }
}
