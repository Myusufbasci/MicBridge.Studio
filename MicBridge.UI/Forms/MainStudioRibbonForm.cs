using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using MicBridge.Business.Audio;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.UI.Controls;

namespace MicBridge.UI.Forms;

/// <summary>Ana stüdyo penceresi: canlı yayın kontrolleri, VU metreler ve 32 slotluk soundboard.</summary>
public partial class MainStudioRibbonForm : BaseStudioForm
{
    private const int MeterIntervalMs = 40;
    private const double MeterFloorDb = -60.0;

    private readonly AppServices _services;
    private readonly IAudioEngineService _engine;
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = MeterIntervalMs };

    private readonly SoundboardPanelControl _soundboard = new() { Dock = DockStyle.Fill };
    private readonly ProgressBarControl _inputMeter = CreateMeter();
    private readonly ProgressBarControl _outputMeter = CreateMeter();
    private readonly NavigationFrame _frame = new() { Dock = DockStyle.Fill };
    private readonly NavigationPage _studioView = new() { Caption = "Stüdyo" };

    private readonly RepositoryItemComboBox _outputRepo = new() { TextEditStyle = TextEditStyles.DisableTextEditor };
    private readonly RepositoryItemComboBox _inputRepo = new() { TextEditStyle = TextEditStyles.DisableTextEditor };
    private readonly RepositoryItemComboBox _presetRepo = new() { TextEditStyle = TextEditStyles.DisableTextEditor };
    private readonly RepositoryItemTrackBar _masterRepo = new() { Minimum = 0, Maximum = 100, TickFrequency = 10 };
    private readonly RepositoryItemTrackBar _duckingRepo = new() { Minimum = 0, Maximum = 100, TickFrequency = 10 };

    private BarEditItem _outputItem = null!;
    private BarEditItem _inputItem = null!;
    private BarEditItem _presetItem = null!;
    private BarEditItem _masterItem = null!;
    private BarEditItem _duckingItem = null!;
    private BarCheckItem _muteItem = null!;
    private BarStaticItem _statusOutput = null!;
    private BarStaticItem _statusCable = null!;
    private BarStaticItem _statusPreset = null!;
    private BarStaticItem _statusMessage = null!;
    private PopupMenu _slotMenu = null!;
    private int _menuSlot;
    // Device/preset combos raise EditValueChanged while being filled; this stops those from reopening devices.
    private bool _loadingCombos;

    /// <summary>Açılır kutuda gösterilen aygıt; Info null ise "varsayılan" veya "mikrofon yok" anlamına gelir.</summary>
    private sealed record DeviceItem(AudioDeviceInfo? Info, string EmptyText)
    {
        public override string ToString() =>
            Info == null ? EmptyText : Info.IsVirtualCable ? $"{Info.Name} (Sanal Kablo)" : Info.Name;
    }

    private sealed record PresetItem(VoicePreset? Preset)
    {
        public override string ToString() => Preset?.PresetName ?? "Efekt yok";
    }

    public MainStudioRibbonForm(AppServices services)
    {
        _services = services;
        _engine = services.Engine;
        InitializeComponent();
        BuildLiveStudioPage();
        BuildSoundboardPage();
        BuildStatusBar();
        BuildBody();
        BuildLibraryPage();
        BuildAiPage();
        BuildReportsPage();
        BuildSlotMenu();

        KeyPreview = true;
        WindowState = FormWindowState.Maximized;
        _uiTimer.Tick += (_, _) => RefreshMeters();
        _services.BackgroundError += (_, ex) => BeginInvokeSafe(() => _statusMessage.Caption = $"Kayıt yazılamadı: {Program.DescribeError(ex)}");
        _engine.SlotStopped += (_, slot) => BeginInvokeSafe(() => _soundboard.RefreshPlaying(_engine.IsSlotPlaying));
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // Subscribed after the handle exists so a held construction-time error can be marshalled safely.
        _engine.EngineError += (_, message) => BeginInvokeSafe(() =>
        {
            _statusMessage.Caption = message;
            ShowWarning(message);
        });

        await RunSafeAsync(async () =>
        {
            LoadDevices();
            await LoadPresetsAsync();
            await LoadSlotsAsync();
        });
        _uiTimer.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _uiTimer.Stop();
        _engine.Dispose();
        base.OnFormClosing(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var chord = HotkeyFormatter.Format(e.KeyData);
        if (chord == null) return;
        // A plain key typed into a text box (e.g. the library search) is text, not a soundboard trigger.
        if ((e.Modifiers & (Keys.Control | Keys.Alt)) == 0 && FocusedControl(this) is TextBoxBase) return;

        var slot = _soundboard.Slots.FirstOrDefault(s => string.Equals(s.HotkeyChord, chord, StringComparison.OrdinalIgnoreCase));
        if (slot == null) return;

        e.Handled = true;
        e.SuppressKeyPress = true;
        ToggleSlot(slot.SlotNumber);
    }

    // ---------------------------------------------------------------- layout

    private void BuildLiveStudioPage()
    {
        _outputItem = AddEditItem("Çıkış Aygıtı", _outputRepo, 260);
        _inputItem = AddEditItem("Mikrofon", _inputRepo, 260);
        _outputRepo.EditValueChanged += (s, _) => OnOutputChanged((s as ComboBoxEdit)?.EditValue as DeviceItem);
        _inputRepo.EditValueChanged += (s, _) => OnInputChanged((s as ComboBoxEdit)?.EditValue as DeviceItem);

        _muteItem = new BarCheckItem(ribbonControl.Manager, false) { Caption = "Mikrofonu Sustur" };
        _muteItem.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default.GetSvgImage("svgimages/icon%20builder/electronics_microphone.svg");
        _muteItem.RibbonStyle = RibbonItemStyles.Large;
        _muteItem.CheckedChanged += (_, _) =>
        {
            _engine.MicrophoneMuted = _muteItem.Checked;
            _muteItem.Caption = _muteItem.Checked ? "Mikrofon Susturuldu" : "Mikrofonu Sustur";
        };

        _masterItem = AddEditItem("Ana Ses", _masterRepo, 180);
        _masterItem.EditValue = 100;
        _masterRepo.EditValueChanged += (s, _) =>
        {
            if (s is TrackBarControl t) _engine.SetMasterVolume(t.Value / 100f);
        };

        _duckingItem = AddEditItem("Ducking", _duckingRepo, 180);
        _duckingItem.EditValue = (int)Math.Round(_engine.DuckingAmount * 100);
        _duckingRepo.EditValueChanged += (s, _) =>
        {
            if (s is TrackBarControl t) _engine.DuckingAmount = t.Value / 100f;
        };

        _presetItem = AddEditItem("Ses Efekti", _presetRepo, 200);
        _presetRepo.EditValueChanged += (s, _) => OnPresetChanged((s as ComboBoxEdit)?.EditValue as PresetItem);

        var devices = new RibbonPageGroup("Aygıtlar");
        devices.ItemLinks.Add(_outputItem);
        devices.ItemLinks.Add(_inputItem);
        var mic = new RibbonPageGroup("Mikrofon");
        mic.ItemLinks.Add(_muteItem);
        var mix = new RibbonPageGroup("Mikser");
        mix.ItemLinks.Add(_masterItem);
        mix.ItemLinks.Add(_duckingItem);
        var effects = new RibbonPageGroup("Efekt");
        effects.ItemLinks.Add(_presetItem);
        pageLive.Groups.AddRange(new[] { devices, mic, mix, effects });
    }

    private void BuildSoundboardPage()
    {
        var panic = new BarButtonItem(ribbonControl.Manager, "Tümünü Durdur") { RibbonStyle = RibbonItemStyles.Large };
        panic.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default.GetSvgImage("svgimages/icon%20builder/security_stop.svg");
        panic.ItemAppearance.Normal.ForeColor = Color.FromArgb(235, 70, 60);
        panic.ItemAppearance.Normal.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        panic.ItemAppearance.Normal.Options.UseForeColor = true;
        panic.ItemAppearance.Normal.Options.UseFont = true;
        panic.ItemClick += (_, _) => StopAllSlots();

        var clear = new BarButtonItem(ribbonControl.Manager, "Slotu Temizle") { RibbonStyle = RibbonItemStyles.Large };
        clear.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default.GetSvgImage("svgimages/xaf/action_clear.svg");
        clear.ItemClick += async (_, _) =>
        {
            if (_soundboard.SelectedSlot is int n)
                await ClearSlotAsync(n);
            else
                ShowInfo("Önce soundboard üzerinden bir slot seçin.");
        };

        var control = new RibbonPageGroup("Kontrol");
        control.ItemLinks.Add(panic);
        var slots = new RibbonPageGroup("Slot");
        slots.ItemLinks.Add(clear);
        pageSoundboard.Groups.AddRange(new[] { control, slots });
    }

    private void BuildStatusBar()
    {
        var statusBar = new RibbonStatusBar { Ribbon = ribbonControl };
        _statusOutput = AddStatus(statusBar, "Çıkış: -");
        _statusCable = AddStatus(statusBar, "Sanal kablo: -");
        _statusPreset = AddStatus(statusBar, "Efekt: Efekt yok");
        _statusMessage = AddStatus(statusBar, string.Empty);
        Controls.Add(statusBar);
        StatusBar = statusBar;
    }

    private void BuildBody()
    {
        var meters = new PanelControl { Dock = DockStyle.Left, Width = 130 };
        meters.Controls.Add(CreateMeterColumn("Çıkış", _outputMeter, DockStyle.Fill));
        meters.Controls.Add(CreateMeterColumn("Giriş", _inputMeter, DockStyle.Left));

        _soundboard.SlotClicked += (_, n) => OnSlotClicked(n);
        _soundboard.SlotMenuRequested += (_, e) =>
        {
            _menuSlot = e.SlotNumber;
            _slotMenu.ShowPopup(e.ScreenPoint);
        };

        _studioView.Controls.Add(_soundboard);
        _studioView.Controls.Add(meters);
        _frame.Pages.Add(_studioView);
        _frame.SelectedPage = _studioView;
        Controls.Add(_frame);
        _frame.BringToFront();

        // The live studio and soundboard pages share one view; other pages get their own views later.
        ribbonControl.SelectedPageChanged += (_, _) =>
        {
            if (ribbonControl.SelectedPage == pageLive || ribbonControl.SelectedPage == pageSoundboard)
                _frame.SelectedPage = _studioView;
        };
    }

    private void BuildSlotMenu()
    {
        var assign = new BarButtonItem(ribbonControl.Manager, "Ses Ata...");
        var clear = new BarButtonItem(ribbonControl.Manager, "Slotu Temizle");
        var settings = new BarButtonItem(ribbonControl.Manager, "Ayarlar...");
        assign.ItemClick += async (_, _) => await AssignSlotAsync(_menuSlot);
        clear.ItemClick += async (_, _) => await ClearSlotAsync(_menuSlot);
        settings.ItemClick += async (_, _) => await EditSlotSettingsAsync(_menuSlot);

        _slotMenu = new PopupMenu(components) { Ribbon = ribbonControl };
        _slotMenu.ItemLinks.AddRange(new BarItem[] { assign, clear, settings });
    }

    private BarEditItem AddEditItem(string caption, RepositoryItem repository, int width)
    {
        ribbonControl.RepositoryItems.Add(repository);
        var item = new BarEditItem(ribbonControl.Manager, repository) { Caption = caption, EditWidth = width };
        return item;
    }

    private BarStaticItem AddStatus(RibbonStatusBar bar, string caption)
    {
        var item = new BarStaticItem { Caption = caption };
        ribbonControl.Items.Add(item);
        bar.ItemLinks.Add(item);
        return item;
    }

    private static ProgressBarControl CreateMeter()
    {
        var meter = new ProgressBarControl { Dock = DockStyle.Fill };
        meter.Properties.ProgressKind = ProgressKind.Vertical;
        meter.Properties.Minimum = 0;
        meter.Properties.Maximum = 100;
        meter.Properties.ShowTitle = false;
        meter.Properties.ProgressViewStyle = ProgressViewStyle.Solid;
        meter.Properties.StartColor = Color.FromArgb(46, 204, 113);
        meter.Properties.EndColor = Color.FromArgb(231, 76, 60);
        meter.Properties.LookAndFeel.UseDefaultLookAndFeel = false;
        meter.Properties.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        return meter;
    }

    private static Control CreateMeterColumn(string caption, ProgressBarControl meter, DockStyle dock)
    {
        var column = new PanelControl { Dock = dock, Width = 62, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 10) };
        var label = new LabelControl
        {
            Text = caption,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 24
        };
        label.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        label.Appearance.Font = new Font("Segoe UI Semibold", 9f);
        column.Controls.Add(meter);
        column.Controls.Add(label);
        return column;
    }

    // ---------------------------------------------------------------- live studio

    private void LoadDevices()
    {
        _loadingCombos = true;
        try
        {
            var outputs = _engine.GetOutputDevices();
            _outputRepo.Items.Clear();
            _outputRepo.Items.Add(new DeviceItem(null, "Varsayılan Çıkış"));
            foreach (var d in outputs) _outputRepo.Items.Add(new DeviceItem(d, string.Empty));

            var inputs = _engine.GetInputDevices();
            _inputRepo.Items.Clear();
            var noMic = new DeviceItem(null, "Mikrofon yok");
            _inputRepo.Items.Add(noMic);
            foreach (var d in inputs) _inputRepo.Items.Add(new DeviceItem(d, string.Empty));
            _inputItem.EditValue = noMic;

            // VB-Audio also exposes "CABLE In 16ch", which is often held by other apps; the standard stereo endpoint goes first.
            var cable = outputs.Where(d => d.IsVirtualCable)
                .OrderByDescending(d => d.Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();
            var preferred = _outputRepo.Items.Cast<DeviceItem>().First(i => i.Info == cable);
            _outputItem.EditValue = preferred;
        }
        finally
        {
            _loadingCombos = false;
        }

        OnOutputChanged(_outputItem.EditValue as DeviceItem);
    }

    private void OnOutputChanged(DeviceItem? item)
    {
        if (_loadingCombos || item == null) return;
        _engine.SelectOutputDevice(item.Info?.Id ?? string.Empty);
        // The engine reports a failed open itself; the status bar must not claim a working route meanwhile.
        bool open = _engine.IsOutputActive;
        _statusOutput.Caption = open ? $"Çıkış: {item}" : $"Çıkış: {item} (açılamadı)";
        bool cablePresent = _engine.GetOutputDevices().Any(d => d.IsVirtualCable);
        _statusCable.Caption = item.Info?.IsVirtualCable == true
            ? open ? "Sanal kablo: Bağlı ✓" : "Sanal kablo: Açılamadı ✗"
            : cablePresent ? "Sanal kablo: Seçili değil" : "Sanal kablo: Bulunamadı ✗";
    }

    private void OnInputChanged(DeviceItem? item)
    {
        if (_loadingCombos || item == null) return;
        _engine.SelectInputDevice(item.Info?.Id);
    }

    private async Task LoadPresetsAsync()
    {
        await using var scope = _services.CreateScope();
        var presets = await scope.Presets.GetAllAsync();
        _loadingCombos = true;
        try
        {
            _presetRepo.Items.Clear();
            var none = new PresetItem(null);
            _presetRepo.Items.Add(none);
            foreach (var p in presets.OrderBy(p => p.PresetName)) _presetRepo.Items.Add(new PresetItem(p));
            _presetItem.EditValue = none;
        }
        finally
        {
            _loadingCombos = false;
        }
    }

    private void OnPresetChanged(PresetItem? item)
    {
        if (_loadingCombos || item == null) return;
        _engine.ApplyVoicePreset(item.Preset);
        _statusPreset.Caption = $"Efekt: {item}";
    }

    private void RefreshMeters()
    {
        _inputMeter.Position = ToMeterPosition(_engine.GetInputMeter());
        _outputMeter.Position = ToMeterPosition(_engine.GetOutputMeter());
        _soundboard.RefreshPlaying(_engine.IsSlotPlaying);
    }

    // Peaks are shown on a decibel scale so quiet speech still moves the meter visibly.
    private static int ToMeterPosition(float peak)
    {
        if (peak <= 0f) return 0;
        double db = 20.0 * Math.Log10(peak);
        return (int)Math.Clamp((db - MeterFloorDb) / -MeterFloorDb * 100.0, 0, 100);
    }

    // ---------------------------------------------------------------- soundboard

    private async Task LoadSlotsAsync()
    {
        List<SoundboardSlot> slots;
        await using (var scope = _services.CreateScope())
            slots = await scope.Soundboard.GetSlotsAsync();

        // Decoding sound files can take a moment, so it runs off the UI thread.
        var missing = await Task.Run(() => slots.Where(s => !TryLoadIntoEngine(s)).Select(s => s.SlotNumber).ToHashSet());
        foreach (var slot in slots)
            _soundboard.SetSlot(slot, missing.Contains(slot.SlotNumber));

        _statusMessage.Caption = missing.Count > 0
            ? $"{missing.Count} slotun ses dosyası bulunamadı veya okunamadı."
            : string.Empty;
    }

    private async Task ReloadSlotAsync(int slotNumber)
    {
        SoundboardSlot? slot;
        await using (var scope = _services.CreateScope())
            slot = (await scope.Soundboard.GetSlotsAsync()).FirstOrDefault(s => s.SlotNumber == slotNumber);
        if (slot == null) return;

        bool ok = await Task.Run(() => TryLoadIntoEngine(slot));
        _soundboard.SetSlot(slot, !ok);
        if (!ok)
            ShowWarning($"Slot {slotNumber} için ses dosyası bulunamadı veya okunamadı:\n{slot.AudioTrack?.FilePath}");
    }

    /// <summary>Slotu motora yükler; dosya yok/bozuksa slotu motorda boşaltır ve false döner.</summary>
    private bool TryLoadIntoEngine(SoundboardSlot slot)
    {
        try
        {
            _engine.LoadSlot(slot);
            return true;
        }
        catch (Exception ex) when (ex is AudioFileNotFoundException or AudioDecodeException)
        {
            // A stale sound from an earlier load must not keep playing on this slot.
            _engine.LoadSlot(new SoundboardSlot(slot.SlotNumber));
            return false;
        }
    }

    private async void OnSlotClicked(int slotNumber)
    {
        var slot = _soundboard.GetSlot(slotNumber);
        if (slot is not { IsAssigned: true })
        {
            await AssignSlotAsync(slotNumber);
            return;
        }

        ToggleSlot(slotNumber);
    }

    private void ToggleSlot(int slotNumber)
    {
        var slot = _soundboard.GetSlot(slotNumber);
        if (slot is not { IsAssigned: true, AudioTrackId: int trackId }) return;

        if (_soundboard.IsFileMissing(slotNumber))
        {
            ShowWarning($"Slot {slotNumber} için ses dosyası bulunamadı:\n{slot.AudioTrack?.FilePath}\n\nDosyayı geri yükleyin veya slota başka bir ses atayın.");
            return;
        }

        try
        {
            if (_engine.IsSlotPlaying(slotNumber))
            {
                _engine.StopSlot(slotNumber);
                LogStop(slotNumber, slot);
            }
            else
            {
                _engine.PlaySlot(slotNumber);
                _services.RunInBackground(s => s.Tracks.RecordPlayAsync(trackId, $"Slot {slotNumber}"));
            }
        }
        catch (Exception ex)
        {
            ShowError($"Ses çalınamadı.\n\nAyrıntı: {Program.DescribeError(ex)}");
        }

        _soundboard.RefreshPlaying(_engine.IsSlotPlaying);
    }

    private void StopAllSlots()
    {
        var playing = _soundboard.Slots.Where(s => _engine.IsSlotPlaying(s.SlotNumber)).ToList();
        _engine.StopAll();
        foreach (var slot in playing)
            LogStop(slot.SlotNumber, slot);
        _soundboard.RefreshPlaying(_engine.IsSlotPlaying);
    }

    private void LogStop(int slotNumber, SoundboardSlot slot)
    {
        var title = slot.AudioTrack?.Title;
        var trackId = slot.AudioTrackId;
        _services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.Stop, $"Slot {slotNumber} durduruldu.", title, trackId));
    }

    private Task AssignSlotAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        List<AudioTrack> tracks;
        await using (var scope = _services.CreateScope())
            tracks = await scope.Tracks.SearchAsync(string.Empty);

        if (tracks.Count == 0)
        {
            ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sekmesinden ses ekleyin.");
            return;
        }

        var current = _soundboard.GetSlot(slotNumber)?.AudioTrackId;
        using var dialog = new TrackPickerDialog(slotNumber, tracks, current);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedTrackId is not int trackId || trackId == current)
            return;

        _engine.StopSlot(slotNumber);
        await using (var scope = _services.CreateScope())
        {
            // Choosing a new sound for an occupied slot is an explicit replace.
            if (current != null)
                await scope.Soundboard.ClearAsync(slotNumber);
            await scope.Soundboard.AssignAsync(slotNumber, trackId);
        }
        await ReloadSlotAsync(slotNumber);
    });

    private Task ClearSlotAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        if (_soundboard.GetSlot(slotNumber) is not { IsAssigned: true }) return;

        _engine.StopSlot(slotNumber);
        await using (var scope = _services.CreateScope())
            await scope.Soundboard.ClearAsync(slotNumber);
        await ReloadSlotAsync(slotNumber);
    });

    private Task EditSlotSettingsAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        await using var scope = _services.CreateScope();
        var slot = (await scope.Soundboard.GetSlotsAsync()).FirstOrDefault(s => s.SlotNumber == slotNumber)
            ?? throw new EntityNotFoundException(nameof(SoundboardSlot), slotNumber);

        using var dialog = new SlotSettingsDialog(slot);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        slot.Volume = dialog.Volume;
        slot.TriggersDucking = dialog.TriggersDucking;
        slot.Loop = dialog.Loop;
        slot.HotkeyChord = dialog.HotkeyChord;
        await scope.Soundboard.UpdateSlotSettingsAsync(slot);
        await ReloadSlotAsync(slotNumber);
    });

    private static Control? FocusedControl(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.ContainsFocus)
                return child.Focused ? child : FocusedControl(child) ?? child;
        }

        return null;
    }

    private void BeginInvokeSafe(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException)
        {
            // The window closed between the check and the call.
        }
    }
}
