using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Mobile-inspired right-hand studio mixer sidebar hosting Virtual Audio Cable routing,
/// live 24-segment LED VU meters, tactile Mic/Effects toggles, Mic Mute/Unmute cue sound
/// assignments, VoicePreset selector, and real-time Master/Mic/Ducking/3-Band EQ/Noise Gate sliders.
/// </summary>
public sealed class LiveMixerPanelControl : XtraUserControl, IStudioThemeAware, IStudioLanguageAware
{
    private readonly IAudioEngineService _audioEngine;
    private readonly IVoicePresetService _presetService;
    private readonly IAudioTrackService _trackService;
    private readonly INotificationService _notifications;
    private readonly StudioUserPreferences _preferences;
    private readonly bool _persistPreferences;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private bool _isUpdatingUi;
    private bool _lastDuckingActive;
    private DateTime _lastMeterPaintUtc = DateTime.MinValue;
    private IReadOnlyList<VoicePreset> _presets = Array.Empty<VoicePreset>();
    private IReadOnlyList<AudioTrack> _tracks = Array.Empty<AudioTrack>();

    // Stacked cards & container panels for uniform zero-glare theming
    private readonly XtraScrollableControl _scrollHost;
    private readonly PanelControl _scrollContainer;
    private readonly PanelControl _deviceCard;
    private readonly PanelControl _vuCard;
    private readonly PanelControl _togglesCard;
    private readonly PanelControl _mixerCard;
    private readonly LabelControl _deviceCardHeader;
    private readonly LabelControl _vuCardHeader;
    private readonly LabelControl _togglesCardHeader;
    private readonly LabelControl _mixerCardHeader;
    private readonly LabelControl _cueSubHeader;
    private readonly LabelControl _outputDeviceLabel;
    private readonly LabelControl _inputDeviceLabel;
    private readonly LabelControl _monitorLabel;
    private readonly LabelControl _cueUnmuteLabel;
    private readonly LabelControl _cueMuteLabel;
    private readonly LabelControl _presetLabel;
    private readonly LabelControl _masterVolumeLabel;
    private readonly LabelControl _micGainLabel;
    private readonly LabelControl _duckingLabel;
    private readonly LabelControl _eqLowLabel;
    private readonly LabelControl _eqMidLabel;
    private readonly LabelControl _eqHighLabel;
    private readonly LabelControl _gateLabel;
    private readonly List<Panel> _surfacePanels = new();
    private readonly List<Panel> _gapPanels = new();
    private readonly List<TrackBarControl> _sliders = new();

    // Section headers
    private readonly List<LabelControl> _sectionHeaders = new();
    private readonly List<LabelControl> _fieldLabels = new();
    private readonly List<LabelControl> _valueLabels = new();

    // Device controls
    private readonly LookUpEdit _outputDeviceLookup;
    private readonly LookUpEdit _inputDeviceLookup;
    private readonly ToggleSwitch _monitorToggle;
    private readonly LabelControl _virtualCableBadge;

    // VU meters
    private readonly StudioVuMeterControl _inputVuMeter;
    private readonly StudioVuMeterControl _outputVuMeter;
    private readonly LabelControl _duckingActiveBadge;

    // Quick toggles + Mic Mute/Unmute cue sounds
    private readonly SimpleButton _micMuteButton;
    private readonly SimpleButton _effectsToggleButton;
    private readonly TableLayoutPanel _togglesGrid;
    private readonly LookUpEdit _micUnmuteSoundLookup;
    private readonly LookUpEdit _micMuteSoundLookup;

    // Presets & sliders
    private readonly LookUpEdit _presetLookup;
    private readonly TrackBarControl _masterVolumeSlider;
    private readonly LabelControl _masterVolumeValue;
    private readonly TrackBarControl _micGainSlider;
    private readonly LabelControl _micGainValue;
    private readonly TrackBarControl _duckingSlider;
    private readonly LabelControl _duckingValue;
    private readonly TrackBarControl _eqLowSlider;
    private readonly LabelControl _eqLowValue;
    private readonly TrackBarControl _eqMidSlider;
    private readonly LabelControl _eqMidValue;
    private readonly TrackBarControl _eqHighSlider;
    private readonly LabelControl _eqHighValue;
    private readonly TrackBarControl _gateSlider;
    private readonly LabelControl _gateValue;

    public event EventHandler? MixerStateChanged;

    public LiveMixerPanelControl(
        IAudioEngineService audioEngine,
        IVoicePresetService presetService,
        IAudioTrackService trackService,
        INotificationService notifications,
        StudioUserPreferences preferences,
        bool persistPreferences = true)
    {
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
        _presetService = presetService ?? throw new ArgumentNullException(nameof(presetService));
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _persistPreferences = persistPreferences;

        Dock = DockStyle.Fill;
        AutoScroll = false;
        Padding = new Padding(0);

        _scrollHost = new XtraScrollableControl
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(0)
        };
        _scrollHost.LookAndFeel.ParentLookAndFeel = UserLookAndFeel.Default;
        _scrollHost.LookAndFeel.UseDefaultLookAndFeel = true;

        _scrollContainer = new PanelControl
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(8, 6, 8, 10)
        };
        _scrollHost.Controls.Add(_scrollContainer);
        Controls.Add(_scrollHost);

        // Build cards in reverse Dock.Top order (bottom-most added first)
        _mixerCard = CreateCard(string.Empty, out _mixerCardHeader, out var mixerBody);
        _togglesCard = CreateCard(string.Empty, out _togglesCardHeader, out var togglesBody);
        _vuCard = CreateCard(string.Empty, out _vuCardHeader, out var vuBody);
        _deviceCard = CreateCard(string.Empty, out _deviceCardHeader, out var deviceBody);

        // 1. Device Card
        _virtualCableBadge = CreateStatusPill(string.Empty);
        _outputDeviceLookup = CreateLookupEdit(string.Empty);
        _inputDeviceLookup = CreateLookupEdit(string.Empty);
        _monitorToggle = new ToggleSwitch
        {
            Dock = DockStyle.Right,
            Width = 98
        };
        _monitorToggle.Toggled += OnMonitorToggled;

        _outputDeviceLookup.EditValueChanged += OnOutputDeviceChanged;
        _inputDeviceLookup.EditValueChanged += OnInputDeviceChanged;

        var monitorRow = CreateSurfacePanel(28, new Padding(0, 2, 0, 0));
        _monitorLabel = CreateFieldLabel(string.Empty);
        _monitorLabel.Dock = DockStyle.Fill;
        monitorRow.Controls.Add(_monitorLabel);
        monitorRow.Controls.Add(_monitorToggle);

        var badgeWrap = CreateSurfacePanel(26, new Padding(0, 3, 0, 0));
        _virtualCableBadge.Dock = DockStyle.Left;
        badgeWrap.Controls.Add(_virtualCableBadge);

        deviceBody.Controls.Add(badgeWrap);
        deviceBody.Controls.Add(monitorRow);
        deviceBody.Controls.Add(WrapField(string.Empty, _inputDeviceLookup, out _inputDeviceLabel));
        deviceBody.Controls.Add(WrapField(string.Empty, _outputDeviceLookup, out _outputDeviceLabel));

        // 2. VU Meter Card
        _inputVuMeter = new StudioVuMeterControl { Dock = DockStyle.Top, Height = 36, MinimumSize = new Size(160, 34) };
        _outputVuMeter = new StudioVuMeterControl { Dock = DockStyle.Top, Height = 36, MinimumSize = new Size(160, 34) };
        _duckingActiveBadge = CreateStatusPill(string.Empty);

        var vuSpacer = CreateSurfacePanel(4);
        var duckWrap = CreateSurfacePanel(24, new Padding(0, 2, 0, 0));
        _duckingActiveBadge.Dock = DockStyle.Left;
        duckWrap.Controls.Add(_duckingActiveBadge);

        vuBody.Controls.Add(duckWrap);
        vuBody.Controls.Add(_outputVuMeter);
        vuBody.Controls.Add(vuSpacer);
        vuBody.Controls.Add(_inputVuMeter);

        // 3. Quick Toggles + Mic Mute/Unmute Cue Sound Card
        _togglesGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        _togglesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _togglesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _togglesGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _micMuteButton = new SimpleButton
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 4, 0),
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 6,
                SvgImageSize = new Size(18, 18)
            }
        };
        _micMuteButton.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _micMuteButton.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _micMuteButton.Click += (_, _) => ToggleMicMute();

        _effectsToggleButton = new SimpleButton
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 0, 0, 0),
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 6,
                SvgImageSize = new Size(18, 18)
            }
        };
        _effectsToggleButton.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _effectsToggleButton.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _effectsToggleButton.Click += (_, _) => ToggleEffects();

        _togglesGrid.Controls.Add(_micMuteButton, 0, 0);
        _togglesGrid.Controls.Add(_effectsToggleButton, 1, 0);

        _micUnmuteSoundLookup = CreateLookupEdit(string.Empty);
        _micUnmuteSoundLookup.EditValueChanged += OnMicCueSoundChanged;

        _micMuteSoundLookup = CreateLookupEdit(string.Empty);
        _micMuteSoundLookup.EditValueChanged += OnMicCueSoundChanged;

        var cueHeaderPanel = CreateSurfacePanel(20, new Padding(0, 6, 0, 0));
        _cueSubHeader = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _cueSubHeader.Appearance.Font = new Font("Segoe UI Semibold", 7.25f, FontStyle.Bold);
        _cueSubHeader.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _cueSubHeader.Appearance.Options.UseFont = true;
        _cueSubHeader.Appearance.Options.UseTextOptions = true;
        _sectionHeaders.Add(_cueSubHeader);
        cueHeaderPanel.Controls.Add(_cueSubHeader);

        // Add bottom-to-top for Dock.Top
        togglesBody.Controls.Add(WrapField(string.Empty, _micMuteSoundLookup, out _cueMuteLabel));
        togglesBody.Controls.Add(WrapField(string.Empty, _micUnmuteSoundLookup, out _cueUnmuteLabel));
        togglesBody.Controls.Add(cueHeaderPanel);
        togglesBody.Controls.Add(_togglesGrid);

        // 4. Mixer & Voice Preset Card
        _presetLookup = CreateLookupEdit(string.Empty);
        _presetLookup.EditValueChanged += OnPresetLookupChanged;

        var masterRow = CreateSliderRow(string.Empty, 0, 100, 100, out _masterVolumeLabel, out _masterVolumeSlider, out _masterVolumeValue);
        var micGainRow = CreateSliderRow(string.Empty, 0, 200, 100, out _micGainLabel, out _micGainSlider, out _micGainValue);
        var duckingRow = CreateSliderRow(string.Empty, 0, 100, 65, out _duckingLabel, out _duckingSlider, out _duckingValue);
        var eqLowRow = CreateSliderRow(string.Empty, -12, 12, 0, out _eqLowLabel, out _eqLowSlider, out _eqLowValue);
        var eqMidRow = CreateSliderRow(string.Empty, -12, 12, 0, out _eqMidLabel, out _eqMidSlider, out _eqMidValue);
        var eqHighRow = CreateSliderRow(string.Empty, -12, 12, 0, out _eqHighLabel, out _eqHighSlider, out _eqHighValue);
        var gateRow = CreateSliderRow(string.Empty, -80, -10, -48, out _gateLabel, out _gateSlider, out _gateValue);

        _masterVolumeSlider.EditValueChanged += (_, _) => OnMixerSlidersChanged();
        _micGainSlider.EditValueChanged += (_, _) => OnMixerSlidersChanged();
        _duckingSlider.EditValueChanged += (_, _) => OnMixerSlidersChanged();
        _eqLowSlider.EditValueChanged += (_, _) => OnDspSlidersChanged();
        _eqMidSlider.EditValueChanged += (_, _) => OnDspSlidersChanged();
        _eqHighSlider.EditValueChanged += (_, _) => OnDspSlidersChanged();
        _gateSlider.EditValueChanged += (_, _) => OnDspSlidersChanged();

        mixerBody.Controls.Add(gateRow);
        mixerBody.Controls.Add(eqHighRow);
        mixerBody.Controls.Add(eqMidRow);
        mixerBody.Controls.Add(eqLowRow);
        mixerBody.Controls.Add(duckingRow);
        mixerBody.Controls.Add(micGainRow);
        mixerBody.Controls.Add(masterRow);
        mixerBody.Controls.Add(WrapField(string.Empty, _presetLookup, out _presetLabel));

        // Stack cards top-to-bottom (remember Dock.Top stacks reverse order)
        _scrollContainer.Controls.Add(_mixerCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_togglesCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_vuCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_deviceCard);

        _audioEngine.MeterUpdated += OnMeterUpdated;

        LoadDevices();
        SyncFromEngine();
        ApplyLanguage();
        ApplyTheme(_palette);
    }

    public async Task RefreshDataAsync()
    {
        LoadDevices();
        await RefreshPresetsAsync();
        await RefreshMicCueTracksAsync();
        SyncFromEngine();
        ScrollToTop();
    }

    public async Task RefreshMicCueTracksAsync()
    {
        try
        {
            _tracks = await _trackService.GetAllAsync();
            BindMicCueLookups();
        }
        catch (Exception ex)
        {
            _notifications.ShowWarning("Mikrofon Ses Listesi", ex.Message);
        }
    }

    private void BindMicCueLookups()
    {
        var items = new List<TrackCueChoiceItem>(_tracks.Count + 1)
        {
            new(0, StudioLocalizationManager.T("common.none_sound"))
        };

        foreach (var t in _tracks.OrderBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase))
        {
            items.Add(new TrackCueChoiceItem(t.Id, t.Title));
        }

        _isUpdatingUi = true;
        try
        {
            BindLookup(_micUnmuteSoundLookup, items, StudioLocalizationManager.T("mixer.cue_unmute"));
            BindLookup(_micMuteSoundLookup, items, StudioLocalizationManager.T("mixer.cue_mute"));

            var unmuteId = _preferences.MicUnmuteTrackId.HasValue && items.Any(i => i.Id == _preferences.MicUnmuteTrackId.Value)
                ? _preferences.MicUnmuteTrackId.Value
                : 0;
            var muteId = _preferences.MicMuteTrackId.HasValue && items.Any(i => i.Id == _preferences.MicMuteTrackId.Value)
                ? _preferences.MicMuteTrackId.Value
                : 0;

            _micUnmuteSoundLookup.EditValue = unmuteId;
            _micMuteSoundLookup.EditValue = muteId;
        }
        finally
        {
            _isUpdatingUi = false;
        }
    }

    public void ScrollToTop()
    {
        _scrollHost.AutoScrollPosition = new Point(0, 0);
        if (_scrollHost.VerticalScroll.Visible)
        {
            _scrollHost.VerticalScroll.Value = 0;
        }
    }

    protected override Point ScrollToControl(Control activeControl)
    {
        // Prevent WinForms from auto-scrolling the mixer sidebar down when editors receive focus.
        return DisplayRectangle.Location;
    }

    public async Task RefreshPresetsAsync()
    {
        try
        {
            _presets = await _presetService.GetAllAsync();
            _isUpdatingUi = true;
            try
            {
                var items = _presets.Select(p => new PresetChoiceItem(
                    p.Id,
                    p.IsAiGenerated ? $"{p.PresetName}  [AI]" : p.PresetName,
                    p)).ToList();

                _presetLookup.Properties.DataSource = items;
                _presetLookup.Properties.DisplayMember = nameof(PresetChoiceItem.DisplayName);
                _presetLookup.Properties.ValueMember = nameof(PresetChoiceItem.Id);
                _presetLookup.Properties.Columns.Clear();
                _presetLookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PresetChoiceItem.DisplayName), "Profil"));

                var active = _audioEngine.ActivePreset;
                if (active is not null && items.Any(i => i.Id == active.Id))
                {
                    _presetLookup.EditValue = active.Id;
                }
                else if (items.Count > 0)
                {
                    _presetLookup.EditValue = items[0].Id;
                    _audioEngine.ApplyVoicePreset(items[0].Preset);
                }
            }
            finally
            {
                _isUpdatingUi = false;
            }

            SyncFromEngine();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Preset Yükleme Hatası", ex.Message);
        }
    }

    public void SelectPreset(VoicePreset preset)
    {
        if (preset is null)
        {
            return;
        }

        _isUpdatingUi = true;
        try
        {
            if (preset.Id > 0)
            {
                _presetLookup.EditValue = preset.Id;
            }
        }
        finally
        {
            _isUpdatingUi = false;
        }

        SyncFromEngine();
        MixerStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ToggleMicMute()
    {
        SetMicMuted(!_audioEngine.IsMicMuted, playCueSound: true);
    }

    /// <summary>
    /// Updates microphone mute state and plays the assigned Mute or Unmute cue sound effect
    /// cleanly without blocking UI or interrupting active soundboard slots.
    /// </summary>
    public void SetMicMuted(bool muted, bool playCueSound = true)
    {
        var changed = _audioEngine.IsMicMuted != muted;
        _audioEngine.IsMicMuted = muted;
        SyncToggleButtons();
        MixerStateChanged?.Invoke(this, EventArgs.Empty);

        if (playCueSound && changed)
        {
            var cueTrackId = muted ? _preferences.MicMuteTrackId : _preferences.MicUnmuteTrackId;
            if (cueTrackId.HasValue && cueTrackId.Value > 0)
            {
                var track = _tracks.FirstOrDefault(t => t.Id == cueTrackId.Value);
                if (track is not null && File.Exists(track.FilePath))
                {
                    _ = PlayCueSoundSafeAsync(track);
                }
            }
        }
    }

    private async Task PlayCueSoundSafeAsync(AudioTrack track)
    {
        try
        {
            await _audioEngine.PreviewFileAsync(track.FilePath, track.DefaultVolume);
        }
        catch
        {
            // Never interrupt microphone toggling on audio device or file errors.
        }
    }

    public void ToggleEffects()
    {
        _audioEngine.AreEffectsEnabled = !_audioEngine.AreEffectsEnabled;
        SyncToggleButtons();
        MixerStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SyncFromEngine()
    {
        _isUpdatingUi = true;
        try
        {
            _masterVolumeSlider.Value = Math.Clamp((int)Math.Round(_audioEngine.MasterVolume * 100f), 0, 100);
            _micGainSlider.Value = Math.Clamp((int)Math.Round(_audioEngine.MicGain * 100f), 0, 200);
            _duckingSlider.Value = Math.Clamp((int)Math.Round(_audioEngine.DuckingAmount * 100f), 0, 100);
            _monitorToggle.IsOn = _audioEngine.IsMonitoring;

            var preset = _audioEngine.ActivePreset;
            if (preset is not null)
            {
                _eqLowSlider.Value = Math.Clamp((int)Math.Round(preset.EqLowGainDb), -12, 12);
                _eqMidSlider.Value = Math.Clamp((int)Math.Round(preset.EqMidGainDb), -12, 12);
                _eqHighSlider.Value = Math.Clamp((int)Math.Round(preset.EqHighGainDb), -12, 12);
                _gateSlider.Value = Math.Clamp((int)Math.Round(preset.GateThresholdDb), -80, -10);
            }

            UpdateValueLabels();
            UpdateVirtualCableBadge();
            SyncToggleButtons();
        }
        finally
        {
            _isUpdatingUi = false;
        }
    }

    public void ApplyLanguage()
    {
        _deviceCardHeader.Text = StudioLocalizationManager.T("mixer.section.devices");
        _vuCardHeader.Text = StudioLocalizationManager.T("mixer.section.vu");
        _togglesCardHeader.Text = StudioLocalizationManager.T("mixer.section.quick_controls");
        _cueSubHeader.Text = StudioLocalizationManager.T("mixer.section.mic_cues");
        _mixerCardHeader.Text = StudioLocalizationManager.T("mixer.section.voice_mixer");

        _outputDeviceLabel.Text = StudioLocalizationManager.T("mixer.output_device");
        _inputDeviceLabel.Text = StudioLocalizationManager.T("mixer.input_device");
        _monitorLabel.Text = StudioLocalizationManager.T("mixer.live_monitor");

        _outputDeviceLookup.Properties.NullText = StudioLocalizationManager.T("mixer.output_placeholder");
        _inputDeviceLookup.Properties.NullText = StudioLocalizationManager.T("mixer.input_placeholder");
        _monitorToggle.Properties.OnText = StudioLocalizationManager.T("common.on");
        _monitorToggle.Properties.OffText = StudioLocalizationManager.T("common.off");

        _inputVuMeter.LabelText = StudioLocalizationManager.T("mixer.vu_input");
        _outputVuMeter.LabelText = StudioLocalizationManager.T("mixer.vu_output");

        _cueUnmuteLabel.Text = StudioLocalizationManager.T("mixer.cue_unmute");
        _cueMuteLabel.Text = StudioLocalizationManager.T("mixer.cue_mute");
        _micUnmuteSoundLookup.Properties.NullText = StudioLocalizationManager.T("common.none_sound");
        _micMuteSoundLookup.Properties.NullText = StudioLocalizationManager.T("common.none_sound");

        _presetLabel.Text = StudioLocalizationManager.T("mixer.active_profile");
        _presetLookup.Properties.NullText = StudioLocalizationManager.T("mixer.profile_placeholder");

        _masterVolumeLabel.Text = StudioLocalizationManager.T("mixer.master_volume");
        _micGainLabel.Text = StudioLocalizationManager.T("mixer.mic_gain");
        _duckingLabel.Text = StudioLocalizationManager.T("mixer.ducking_amount");
        _eqLowLabel.Text = StudioLocalizationManager.T("mixer.eq_low");
        _eqMidLabel.Text = StudioLocalizationManager.T("mixer.eq_mid");
        _eqHighLabel.Text = StudioLocalizationManager.T("mixer.eq_high");
        _gateLabel.Text = StudioLocalizationManager.T("mixer.noise_gate");

        BindMicCueLookups();
        UpdateVirtualCableBadge();
        UpdateDuckingBadge(_lastDuckingActive);
        SyncToggleButtons();
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        _scrollHost.BackColor = _palette.Background;
        _scrollHost.ForeColor = _palette.Text;
        _scrollHost.Appearance.BackColor = _palette.Background;
        _scrollHost.Appearance.Options.UseBackColor = true;

        _scrollContainer.Appearance.BackColor = _palette.Background;
        _scrollContainer.Appearance.Options.UseBackColor = true;

        StudioThemeManager.StylePanelCard(_deviceCard, _palette);
        StudioThemeManager.StylePanelCard(_vuCard, _palette);
        StudioThemeManager.StylePanelCard(_togglesCard, _palette);
        StudioThemeManager.StylePanelCard(_mixerCard, _palette);

        foreach (var surfacePanel in _surfacePanels)
        {
            surfacePanel.BackColor = _palette.Surface;
        }

        foreach (var gap in _gapPanels)
        {
            gap.BackColor = _palette.Background;
        }

        _togglesGrid.BackColor = _palette.Surface;

        foreach (var header in _sectionHeaders)
        {
            header.Appearance.ForeColor = _palette.Muted;
            header.Appearance.Options.UseForeColor = true;
        }

        foreach (var label in _fieldLabels)
        {
            label.Appearance.ForeColor = _palette.Secondary;
            label.Appearance.Options.UseForeColor = true;
        }

        foreach (var val in _valueLabels)
        {
            val.Appearance.ForeColor = _palette.Text;
            val.Appearance.Options.UseForeColor = true;
        }

        StudioThemeManager.StyleEditor(_outputDeviceLookup, _palette);
        StudioThemeManager.StyleEditor(_inputDeviceLookup, _palette);
        StudioThemeManager.StyleEditor(_presetLookup, _palette);
        StudioThemeManager.StyleEditor(_micUnmuteSoundLookup, _palette);
        StudioThemeManager.StyleEditor(_micMuteSoundLookup, _palette);

        StudioThemeManager.StyleToggleSwitch(_monitorToggle, _palette, _palette.Surface);

        foreach (var slider in _sliders)
        {
            StudioThemeManager.StyleTrackBar(slider, _palette, _palette.Surface);
        }

        _inputVuMeter.ApplyTheme(_palette);
        _outputVuMeter.ApplyTheme(_palette);

        UpdateVirtualCableBadge();
        UpdateDuckingBadge(false);
        SyncToggleButtons();
    }

    private void OnMicCueSoundChanged(object? sender, EventArgs e)
    {
        if (_isUpdatingUi)
        {
            return;
        }

        _preferences.MicUnmuteTrackId = _micUnmuteSoundLookup.EditValue is int unmuteId && unmuteId > 0
            ? unmuteId
            : null;
        _preferences.MicMuteTrackId = _micMuteSoundLookup.EditValue is int muteId && muteId > 0
            ? muteId
            : null;

        if (_persistPreferences)
        {
            StudioUserPreferences.Save(_preferences);
        }
    }

    private void LoadDevices()
    {
        _isUpdatingUi = true;
        try
        {
            var outputs = _audioEngine.GetOutputDevices()
                .Select(d => new DeviceChoiceItem(d.DeviceId, d.ToString(), d))
                .ToList();
            var inputs = _audioEngine.GetInputDevices()
                .Select(d => new DeviceChoiceItem(d.DeviceId, d.ToString(), d))
                .ToList();

            BindLookup(_outputDeviceLookup, outputs, "Çıkış Cihazı");
            BindLookup(_inputDeviceLookup, inputs, "Giriş Mikrofonu");

            if (_audioEngine.SelectedOutputDevice is not null)
            {
                _outputDeviceLookup.EditValue = _audioEngine.SelectedOutputDevice.DeviceId;
            }
            else if (outputs.Count > 0)
            {
                _outputDeviceLookup.EditValue = outputs[0].Id;
            }

            if (_audioEngine.SelectedInputDevice is not null)
            {
                _inputDeviceLookup.EditValue = _audioEngine.SelectedInputDevice.DeviceId;
            }
            else if (inputs.Count > 0)
            {
                _inputDeviceLookup.EditValue = inputs[0].Id;
            }

            UpdateVirtualCableBadge();
        }
        finally
        {
            _isUpdatingUi = false;
        }
    }

    private static void BindLookup<T>(LookUpEdit edit, IReadOnlyList<T> items, string caption)
    {
        edit.Properties.DataSource = items;
        edit.Properties.DisplayMember = "DisplayName";
        edit.Properties.ValueMember = "Id";
        edit.Properties.Columns.Clear();
        edit.Properties.Columns.Add(new LookUpColumnInfo("DisplayName", caption));
        edit.Properties.ShowHeader = false;
        edit.Properties.ShowFooter = false;
        edit.Properties.DropDownRows = Math.Clamp(items.Count, 2, 8);
    }

    private void OnOutputDeviceChanged(object? sender, EventArgs e)
    {
        if (_isUpdatingUi || _outputDeviceLookup.EditValue is not string id || string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        try
        {
            _audioEngine.SelectOutputDevice(id);
            UpdateVirtualCableBadge();
            MixerStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _notifications.ShowWarning("Çıkış Cihazı", ex.Message);
        }
    }

    private void OnInputDeviceChanged(object? sender, EventArgs e)
    {
        if (_isUpdatingUi || _inputDeviceLookup.EditValue is not string id || string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        try
        {
            _audioEngine.SelectInputDevice(id);
            MixerStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _notifications.ShowWarning("Giriş Cihazı", ex.Message);
        }
    }

    private void OnMonitorToggled(object? sender, EventArgs e)
    {
        if (_isUpdatingUi)
        {
            return;
        }

        try
        {
            if (_monitorToggle.IsOn)
            {
                _audioEngine.StartMonitoring();
                _notifications.ShowInfo("Canlı Monitör", "Mikrofon → Çıkış yönlendirmesi başlatıldı.");
            }
            else
            {
                _audioEngine.StopMonitoring();
            }

            MixerStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _isUpdatingUi = true;
            _monitorToggle.IsOn = _audioEngine.IsMonitoring;
            _isUpdatingUi = false;
            _notifications.ShowWarning("Monitör Başlatılamadı", ex.Message);
        }
    }

    private async void OnPresetLookupChanged(object? sender, EventArgs e)
    {
        if (_isUpdatingUi || _presetLookup.EditValue is not int presetId)
        {
            return;
        }

        try
        {
            var applied = await _presetService.ApplyPresetAsync(presetId);
            SyncFromEngine();
            _notifications.ShowInfo("Ses Profili Aktif", $"{applied.PresetName} DSP ayarları uygulandı.");
            MixerStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Preset Uygulanamadı", ex.Message);
        }
    }

    private void OnMixerSlidersChanged()
    {
        if (_isUpdatingUi)
        {
            return;
        }

        _audioEngine.MasterVolume = _masterVolumeSlider.Value / 100f;
        _audioEngine.MicGain = _micGainSlider.Value / 100f;
        _audioEngine.DuckingAmount = _duckingSlider.Value / 100f;
        UpdateValueLabels();
        MixerStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDspSlidersChanged()
    {
        if (_isUpdatingUi)
        {
            return;
        }

        UpdateValueLabels();

        var basePreset = _audioEngine.ActivePreset;
        var livePreset = new VoicePreset
        {
            Id = basePreset?.Id ?? 0,
            PresetName = basePreset?.PresetName ?? "Özel Canlı Ayar",
            Description = basePreset?.Description ?? "Canlı mikser üzerinden ayarlandı.",
            PitchShiftSemitones = basePreset?.PitchShiftSemitones ?? 0f,
            LimiterThresholdDb = basePreset?.LimiterThresholdDb ?? -1.5f,
            IsAiGenerated = basePreset?.IsAiGenerated ?? false,
            EqLowGainDb = _eqLowSlider.Value,
            EqMidGainDb = _eqMidSlider.Value,
            EqHighGainDb = _eqHighSlider.Value,
            GateThresholdDb = _gateSlider.Value
        };

        _audioEngine.ApplyVoicePreset(livePreset);
    }

    private void UpdateValueLabels()
    {
        _masterVolumeValue.Text = $"{_masterVolumeSlider.Value}%";
        _micGainValue.Text = $"{_micGainSlider.Value}%";
        _duckingValue.Text = $"{_duckingSlider.Value}%";
        _eqLowValue.Text = $"{_eqLowSlider.Value:+0;-0;0} dB";
        _eqMidValue.Text = $"{_eqMidSlider.Value:+0;-0;0} dB";
        _eqHighValue.Text = $"{_eqHighSlider.Value:+0;-0;0} dB";
        _gateValue.Text = $"{_gateSlider.Value} dB";
    }

    private void UpdateVirtualCableBadge()
    {
        var active = _audioEngine.IsVirtualCableActive;
        _virtualCableBadge.Text = active
            ? StudioLocalizationManager.T("mixer.cable_active")
            : StudioLocalizationManager.T("mixer.cable_standard");
        var tint = active ? _palette.Accent : _palette.Secondary;
        var bg = active ? _palette.AccentSurfaceTint(0.18) : _palette.Surface2;
        var border = active
            ? StudioPaletteTokens.Blend(_palette.Accent, _palette.Border, 0.35)
            : _palette.Border;
        StudioThemeManager.StylePillLabel(_virtualCableBadge, bg, tint, border, StudioShapeTokens.PillCornerRadiusPx);
    }

    private void UpdateDuckingBadge(bool isDucking)
    {
        _lastDuckingActive = isDucking;
        _duckingActiveBadge.Text = isDucking
            ? StudioLocalizationManager.T("mixer.ducking_active")
            : StudioLocalizationManager.T("mixer.ducking_idle");
        var fg = isDucking ? _palette.Amber : _palette.Muted;
        var bg = isDucking
            ? StudioPaletteTokens.Blend(_palette.Amber, _palette.Surface2, 0.22)
            : _palette.Surface2;
        var border = isDucking
            ? StudioPaletteTokens.Blend(_palette.Amber, _palette.Border, 0.35)
            : _palette.Border;
        StudioThemeManager.StylePillLabel(_duckingActiveBadge, bg, fg, border, StudioShapeTokens.PillCornerRadiusPx);
    }

    private void SyncToggleButtons()
    {
        var muted = _audioEngine.IsMicMuted;
        _micMuteButton.Text = muted
            ? StudioLocalizationManager.TM("mixer.btn_mic_muted")
            : StudioLocalizationManager.TM("mixer.btn_mic_on");
        StudioThemeManager.StyleButton(_micMuteButton, _palette);

        var micBg = muted
            ? StudioPaletteTokens.Blend(_palette.Amber, _palette.Surface2, 0.24)
            : _palette.Surface2;
        var micFg = muted ? _palette.Amber : _palette.Text;
        var micBorder = muted ? _palette.Amber : _palette.BorderStrong;

        _micMuteButton.ImageOptions.SvgImage = StudioSvgIcons.Get(muted ? "mic_off" : "mic", micFg);
        ApplyTactileButtonColors(_micMuteButton, micBg, micFg, micBorder);

        var fxOn = _audioEngine.AreEffectsEnabled;
        _effectsToggleButton.Text = fxOn
            ? StudioLocalizationManager.TM("mixer.btn_fx_active")
            : StudioLocalizationManager.TM("mixer.btn_fx_bypass");
        StudioThemeManager.StyleButton(_effectsToggleButton, _palette);

        var fxBg = fxOn ? _palette.AccentSurfaceTint(0.22) : _palette.Surface2;
        var fxFg = fxOn ? _palette.Accent : _palette.Muted;
        var fxBorder = fxOn ? _palette.Accent : _palette.BorderStrong;

        _effectsToggleButton.ImageOptions.SvgImage = StudioSvgIcons.Get("effects", fxFg);
        ApplyTactileButtonColors(_effectsToggleButton, fxBg, fxFg, fxBorder);
    }

    private void ApplyTactileButtonColors(SimpleButton btn, Color bg, Color fg, Color border)
    {
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = fg;
        btn.Appearance.BorderColor = border;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = true;

        btn.AppearanceHovered.BackColor = StudioPaletteTokens.Blend(fg, bg, 0.12);
        btn.AppearanceHovered.ForeColor = fg;
        btn.AppearanceHovered.BorderColor = fg;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
        btn.AppearanceHovered.Options.UseBorderColor = true;

        btn.AppearancePressed.BackColor = StudioPaletteTokens.Blend(fg, bg, 0.22);
        btn.AppearancePressed.ForeColor = fg;
        btn.AppearancePressed.BorderColor = fg;
        btn.AppearancePressed.Options.UseBackColor = true;
        btn.AppearancePressed.Options.UseForeColor = true;
        btn.AppearancePressed.Options.UseBorderColor = true;

        btn.Invalidate();
    }

    private void OnMeterUpdated(object? sender, AudioMeterReadingDto reading)
    {
        var now = DateTime.UtcNow;
        if ((now - _lastMeterPaintUtc).TotalMilliseconds < 36)
        {
            return;
        }

        _lastMeterPaintUtc = now;

        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke((Action)(() =>
            {
                if (IsDisposed)
                {
                    return;
                }

                _inputVuMeter.UpdateLevel(reading.InputPeak, reading.InputRms, false);
                _outputVuMeter.UpdateLevel(reading.OutputPeak, reading.OutputRms, reading.IsClipping);
                UpdateDuckingBadge(reading.IsDuckingActive);
            }));
        }
        catch
        {
            // Ignore during control teardown.
        }
    }

    private PanelControl CreateCard(string title, out LabelControl headerLabel, out Panel body)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 10, 12, 12)
        };

        headerLabel = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 0, 0, 6)
        };
        headerLabel.Appearance.Font = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        headerLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        headerLabel.Appearance.Options.UseFont = true;
        headerLabel.Appearance.Options.UseTextOptions = true;
        _sectionHeaders.Add(headerLabel);

        body = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        _surfacePanels.Add(body);

        card.Controls.Add(body);
        card.Controls.Add(headerLabel);
        return card;
    }

    private Panel CreateSurfacePanel(int height, Padding? padding = null)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = height,
            Padding = padding ?? Padding.Empty
        };
        _surfacePanels.Add(panel);
        return panel;
    }

    private Panel CreateCardGap()
    {
        var gap = new Panel { Dock = DockStyle.Top, Height = 8 };
        _gapPanels.Add(gap);
        return gap;
    }

    private LookUpEdit CreateLookupEdit(string nullText)
    {
        var lookup = new LookUpEdit
        {
            Dock = DockStyle.Top,
            Height = 24
        };
        lookup.Properties.NullText = nullText;
        lookup.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        lookup.Properties.SearchMode = SearchMode.AutoFilter;
        lookup.Properties.Appearance.Font = new Font("Segoe UI", 8.5f);
        lookup.Properties.Appearance.Options.UseFont = true;
        return lookup;
    }

    private Panel WrapField(string labelText, Control editor, out LabelControl label)
    {
        var container = CreateSurfacePanel(40, new Padding(0, 1, 0, 2));
        label = CreateFieldLabel(labelText);
        label.Dock = DockStyle.Top;
        label.Height = 14;

        container.Controls.Add(editor);
        container.Controls.Add(label);
        return container;
    }

    private LabelControl CreateFieldLabel(string text)
    {
        var lbl = new LabelControl
        {
            Text = text,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lbl.Appearance.Font = new Font("Segoe UI", 8f);
        lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        lbl.Appearance.Options.UseFont = true;
        lbl.Appearance.Options.UseTextOptions = true;
        _fieldLabels.Add(lbl);
        return lbl;
    }

    private static LabelControl CreateStatusPill(string text)
    {
        var pill = new LabelControl
        {
            Text = text,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(10, 3, 10, 3)
        };
        pill.Appearance.Font = new Font("Consolas", 7.5f, FontStyle.Bold);
        pill.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        pill.Appearance.Options.UseFont = true;
        pill.Appearance.Options.UseTextOptions = true;
        return pill;
    }

    private Panel CreateSliderRow(
        string caption,
        int min,
        int max,
        int initial,
        out LabelControl captionLabel,
        out TrackBarControl slider,
        out LabelControl valueLabel)
    {
        var panel = CreateSurfacePanel(48, new Padding(0, 2, 0, 4));
        var topRow = CreateSurfacePanel(16);

        captionLabel = CreateFieldLabel(caption);
        captionLabel.Dock = DockStyle.Fill;

        valueLabel = new LabelControl
        {
            Dock = DockStyle.Right,
            Width = 56,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = initial.ToString()
        };
        valueLabel.Appearance.Font = new Font("Consolas", 8f, FontStyle.Bold);
        valueLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        valueLabel.Appearance.Options.UseFont = true;
        valueLabel.Appearance.Options.UseTextOptions = true;
        _valueLabels.Add(valueLabel);

        topRow.Controls.Add(captionLabel);
        topRow.Controls.Add(valueLabel);

        slider = new TrackBarControl
        {
            Dock = DockStyle.Top,
            Height = 26
        };
        slider.Properties.Minimum = min;
        slider.Properties.Maximum = max;
        slider.Properties.TickStyle = TickStyle.None;
        slider.Properties.ShowLabels = false;
        slider.Properties.AutoSize = false;
        slider.Value = Math.Clamp(initial, min, max);
        _sliders.Add(slider);

        panel.Controls.Add(slider);
        panel.Controls.Add(topRow);
        return panel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _audioEngine.MeterUpdated -= OnMeterUpdated;
        }

        base.Dispose(disposing);
    }

    private sealed record DeviceChoiceItem(string Id, string DisplayName, AudioDeviceDto Device);
    private sealed record PresetChoiceItem(int Id, string DisplayName, VoicePreset Preset);
    private sealed record TrackCueChoiceItem(int Id, string DisplayName);
}
