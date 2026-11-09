using MicBridge.Business.Audio;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.UI;

/// <summary>Ayarlar sayfasında gösterilen genel kısayol ve kaydının başarılı olup olmadığı.</summary>
public sealed record HotkeyBinding(string Chord, string Action, bool Registered);

/// <summary>
/// Deck ve Stüdyo pencerelerinin paylaştığı durum: favoriler, kütüphane, ses efektleri, aygıtlar ve mikser.
/// Tüm üyeler arayüz iş parçacığından çağrılır; olaylar da arayüz iş parçacığında tetiklenir.
/// Veritabanı işlemleri her seferinde yeni bir <see cref="DataScope"/> ile yapılır.
/// </summary>
public sealed class StudioController
{
    private readonly SynchronizationContext _ui;
    private Dictionary<int, SoundboardSlot> _favorites = new();
    private HashSet<int> _missing = new();
    private float _masterVolume = 1f;

    public StudioController(AppServices services)
    {
        Services = services;
        Engine = services.Engine;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        // Engine errors arrive on audio/timer threads.
        Engine.EngineError += (_, message) => _ui.Post(_ =>
        {
            RouteChanged?.Invoke(this, EventArgs.Empty);
            EngineError?.Invoke(this, message);
        }, null);
    }

    public AppServices Services { get; }
    public IAudioEngineService Engine { get; }

    /// <summary>Tüm kütüphane (kategori ve etiketleriyle), en çok çalınan başta.</summary>
    public IReadOnlyList<AudioTrack> Tracks { get; private set; } = Array.Empty<AudioTrack>();
    public IReadOnlyList<Category> Categories { get; private set; } = Array.Empty<Category>();
    public IReadOnlyList<VoicePreset> Presets { get; private set; } = Array.Empty<VoicePreset>();

    /// <summary>Mikrofona uygulanan efekt; kaydedilmemiş bir AI efekti de olabilir (Id = 0).</summary>
    public VoicePreset? ActivePreset { get; private set; }

    public IReadOnlyList<AudioDeviceInfo> OutputDevices { get; private set; } = Array.Empty<AudioDeviceInfo>();
    public IReadOnlyList<AudioDeviceInfo> InputDevices { get; private set; } = Array.Empty<AudioDeviceInfo>();
    public AudioDeviceInfo? SelectedOutput { get; private set; }
    public AudioDeviceInfo? SelectedInput { get; private set; }
    public IReadOnlyList<HotkeyBinding> Hotkeys { get; set; } = Array.Empty<HotkeyBinding>();

    public event EventHandler? LibraryChanged;
    public event EventHandler? FavoritesChanged;
    public event EventHandler? PresetsChanged;
    /// <summary>Çıkış/giriş aygıtı veya çıkış durumu değişti.</summary>
    public event EventHandler? RouteChanged;
    /// <summary>Master, mikrofon, ducking veya susturma değişti (iki pencere eşitlenir).</summary>
    public event EventHandler? MixerChanged;
    public event EventHandler<string>? EngineError;

    // ------------------------------------------------------------------ route & mixer

    /// <summary>Çıkış aygıtının kısa adı (örn. "CABLE Input").</summary>
    public string OutputName => SelectedOutput is { } d ? ShortName(d.Name) : "Varsayılan çıkış";

    /// <summary>Çıkış yolunda sorun varsa kısa açıklaması; her şey yolundaysa null.</summary>
    public string? OutputProblem =>
        !Engine.IsOutputActive ? "Çıkış açılamadı"
        : !OutputDevices.Any(d => d.IsVirtualCable) ? "Kablo bulunamadı"
        : null;

    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            Engine.SetMasterVolume(value);
            _masterVolume = value;
            MixerChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public float MicrophoneVolume
    {
        get => Engine.MicrophoneVolume;
        set
        {
            Engine.MicrophoneVolume = value;
            MixerChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public float DuckingAmount
    {
        get => Engine.DuckingAmount;
        set
        {
            Engine.DuckingAmount = value;
            MixerChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool MicrophoneMuted
    {
        get => Engine.MicrophoneMuted;
        set
        {
            Engine.MicrophoneMuted = value;
            MixerChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Veritabanını ve aygıtları yükler; varsa sanal kabloyu çıkış olarak seçer.</summary>
    public async Task InitializeAsync()
    {
        RefreshDevices(selectPreferredOutput: true);
        await ReloadPresetsAsync();
        await ReloadLibraryAsync();
        await ReloadFavoritesAsync();
    }

    public void RefreshDevices(bool selectPreferredOutput = false)
    {
        OutputDevices = Engine.GetOutputDevices();
        InputDevices = Engine.GetInputDevices();
        if (selectPreferredOutput)
        {
            // VB-Audio also exposes "CABLE In 16ch", which other apps often hold; the stereo endpoint goes first.
            var cable = OutputDevices.Where(d => d.IsVirtualCable)
                .OrderByDescending(d => d.Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();
            SelectOutput(cable);
            return;
        }

        RouteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Çıkışı açar; null varsayılan çıkış aygıtıdır. Açılamazsa motor <see cref="EngineError"/> bildirir.</summary>
    public void SelectOutput(AudioDeviceInfo? device)
    {
        Engine.SelectOutputDevice(device?.Id ?? string.Empty);
        SelectedOutput = device;
        RouteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Mikrofonu açar; null mikrofonu kapatır.</summary>
    public void SelectInput(AudioDeviceInfo? device)
    {
        Engine.SelectInputDevice(device?.Id);
        SelectedInput = device;
        RouteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>"CABLE Input (VB-Audio Virtual Cable)" → "CABLE Input".</summary>
    public static string ShortName(string deviceName)
    {
        int paren = deviceName.IndexOf(" (", StringComparison.Ordinal);
        return paren > 0 ? deviceName[..paren] : deviceName;
    }

    // ------------------------------------------------------------------ library

    public async Task ReloadLibraryAsync()
    {
        await using (var scope = Services.CreateScope())
        {
            Tracks = (await scope.Tracks.SearchAsync(string.Empty))
                .OrderByDescending(t => t.PlayCount).ThenBy(t => t.Title, StringComparer.CurrentCulture).ToList();
            Categories = (await scope.Categories.GetAllAsync()).OrderBy(c => c.Name, StringComparer.CurrentCulture).ToList();
        }

        LibraryChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Sesi çalıyorsa durdurur, çalmıyorsa favorilerle aynı ses yolundan çalar (birden çok ses üst üste çalabilir).</summary>
    public async Task ToggleTrackAsync(AudioTrack track)
    {
        if (Engine.IsTrackPlaying(track.Id))
        {
            Engine.StopTrack(track.Id);
            LogStop(track.Title, track.Id, "Kütüphane");
            return;
        }

        // Decoding a whole file is too slow for the UI thread.
        await Task.Run(() => Engine.PlayTrack(track));
        RecordPlay(track.Id, "Kütüphane");
    }

    /// <summary>Sesi kütüphaneden siler; onu kullanan favoriler boşalır (dosya diskten silinmez).</summary>
    public async Task DeleteTrackAsync(AudioTrack track)
    {
        var used = _favorites.Values.Where(s => s.AudioTrackId == track.Id).Select(s => s.SlotNumber).ToList();
        foreach (var n in used) Engine.StopSlot(n);
        Engine.StopTrack(track.Id);

        await using (var scope = Services.CreateScope())
            await scope.Tracks.DeleteAsync(track.Id);

        await ReloadLibraryAsync();
        if (used.Count > 0) await ReloadFavoritesAsync();
    }

    // ------------------------------------------------------------------ favourites

    public SoundboardSlot? GetFavorite(int slotNumber) => _favorites.GetValueOrDefault(slotNumber);

    public bool IsFavoriteMissing(int slotNumber) => _missing.Contains(slotNumber);

    /// <summary>Sesin atandığı favori numaraları.</summary>
    public IReadOnlyList<int> FavoritesOf(int trackId) =>
        _favorites.Values.Where(s => s.AudioTrackId == trackId).Select(s => s.SlotNumber).OrderBy(n => n).ToList();

    public int AssignedFavoriteCount => _favorites.Values.Count(s => s.IsAssigned);

    public async Task ReloadFavoritesAsync()
    {
        List<SoundboardSlot> slots;
        await using (var scope = Services.CreateScope())
            slots = await scope.Soundboard.GetSlotsAsync();

        // Decoding sound files can take a moment, so it runs off the UI thread.
        _missing = await Task.Run(() => slots.Where(s => !TryLoadIntoEngine(s)).Select(s => s.SlotNumber).ToHashSet());
        _favorites = slots.ToDictionary(s => s.SlotNumber);
        FavoritesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Favoriyi çalar veya çalıyorsa durdurur. Boş favoride false döner; dosyası bulunamayan favoride
    /// <see cref="AudioFileNotFoundException"/> fırlatır.
    /// </summary>
    public bool ToggleFavorite(int slotNumber)
    {
        if (GetFavorite(slotNumber) is not { IsAssigned: true, AudioTrackId: int trackId } slot) return false;
        if (_missing.Contains(slotNumber))
            throw new AudioFileNotFoundException(slot.AudioTrack?.FilePath ?? string.Empty);

        if (Engine.IsSlotPlaying(slotNumber))
        {
            Engine.StopSlot(slotNumber);
            LogStop(slot.AudioTrack?.Title, trackId, $"Favori {slotNumber}");
        }
        else
        {
            Engine.PlaySlot(slotNumber);
            RecordPlay(trackId, $"Favori {slotNumber}");
        }

        return true;
    }

    /// <summary>Sesi favoriye atar; favori doluysa içindeki sesin yerine geçer.</summary>
    public async Task AssignFavoriteAsync(int slotNumber, int trackId)
    {
        Engine.StopSlot(slotNumber);
        await using (var scope = Services.CreateScope())
        {
            if (GetFavorite(slotNumber) is { IsAssigned: true } current && current.AudioTrackId != trackId)
                await scope.Soundboard.ClearAsync(slotNumber);
            await scope.Soundboard.AssignAsync(slotNumber, trackId);
        }

        await ReloadFavoritesAsync();
    }

    public async Task ClearFavoriteAsync(int slotNumber)
    {
        Engine.StopSlot(slotNumber);
        await using (var scope = Services.CreateScope())
            await scope.Soundboard.ClearAsync(slotNumber);
        await ReloadFavoritesAsync();
    }

    public async Task SaveFavoriteSettingsAsync(int slotNumber, float volume, bool triggersDucking, bool loop)
    {
        await using (var scope = Services.CreateScope())
        {
            var slot = (await scope.Soundboard.GetSlotsAsync()).FirstOrDefault(s => s.SlotNumber == slotNumber)
                       ?? throw new EntityNotFoundException(nameof(SoundboardSlot), slotNumber);
            slot.Volume = volume;
            slot.TriggersDucking = triggersDucking;
            slot.Loop = loop;
            await scope.Soundboard.UpdateSlotSettingsAsync(slot);
        }

        await ReloadFavoritesAsync();
    }

    /// <summary>Favoriler ve kütüphaneden çalan her sesi durdurur (panik düğmesi).</summary>
    public void StopAll()
    {
        var slots = _favorites.Values.Where(s => Engine.IsSlotPlaying(s.SlotNumber)).ToList();
        var tracks = Tracks.Where(t => Engine.IsTrackPlaying(t.Id)).ToList();
        Engine.StopAll();
        foreach (var slot in slots) LogStop(slot.AudioTrack?.Title, slot.AudioTrackId, $"Favori {slot.SlotNumber}");
        foreach (var track in tracks) LogStop(track.Title, track.Id, "Kütüphane");
    }

    // ------------------------------------------------------------------ presets

    public async Task ReloadPresetsAsync()
    {
        await using (var scope = Services.CreateScope())
            Presets = (await scope.Presets.GetAllAsync()).OrderBy(p => p.PresetName, StringComparer.CurrentCulture).ToList();

        // A saved active preset follows its edited or deleted row; an unsaved AI preset stays as it is.
        if (ActivePreset is { Id: > 0 } active)
        {
            ApplyPreset(Presets.FirstOrDefault(p => p.Id == active.Id));
            return;
        }

        PresetsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyPreset(VoicePreset? preset)
    {
        Engine.ApplyVoicePreset(preset);
        ActivePreset = preset;
        PresetsChanged?.Invoke(this, EventArgs.Empty);
    }

    // ------------------------------------------------------------------ helpers

    private bool TryLoadIntoEngine(SoundboardSlot slot)
    {
        try
        {
            Engine.LoadSlot(slot);
            return true;
        }
        catch (Exception ex) when (ex is AudioFileNotFoundException or AudioDecodeException)
        {
            // A stale sound from an earlier load must not keep playing on this slot.
            Engine.LoadSlot(new SoundboardSlot(slot.SlotNumber));
            return false;
        }
    }

    private void RecordPlay(int trackId, string details)
    {
        // The in-memory copy follows the database so lists show the new count without a reload.
        if (Tracks.FirstOrDefault(t => t.Id == trackId) is { } track) track.PlayCount++;
        Services.RunInBackground(s => s.Tracks.RecordPlayAsync(trackId, details));
    }

    private void LogStop(string? title, int? trackId, string source) =>
        Services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.Stop, $"{source} durduruldu.", title, trackId));
}
