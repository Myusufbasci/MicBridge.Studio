using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Controls;
using MicBridge.UI.Reports;
using MicBridge.UI.Services;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// Primary MicBridge Studio DevExpress RibbonForm orchestrating the 12-Pad Soundboard,
/// Audio Library, Google Gemini AI Studio, on-demand XtraReport export/preview,
/// collapsible Live Mixer DockPanel with Mic Mute/Unmute cue sounds, and Quick Library drawer.
/// </summary>
public sealed class MainStudioRibbonForm : BaseStudioForm
{
    private const uint PwRenderFullContent = 0x00000002;
    private static readonly Size FixedWindowSize = new(1340, 840);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    private readonly ISoundboardService _soundboardService;
    private readonly IAudioTrackService _trackService;
    private readonly ICategoryService _categoryService;
    private readonly IVoicePresetService _presetService;
    private readonly IAudioEngineService _audioEngine;
    private readonly IAiAssistantService _aiService;
    private readonly DevExpressNotificationService _notifications;
    private readonly StudioUserPreferences _preferences;
    private readonly bool _isSmokeCapture;

    // Core UI containers
    private readonly RibbonControl _ribbon;
    private readonly RibbonStatusBar _statusBar;
    private readonly DockManager _dockManager;
    private readonly DockPanel _mixerDockPanel;
    private readonly DockPanel _quickLibraryDockPanel;
    private readonly PanelControl _navStripPanel;
    private readonly FlowLayoutPanel _navLeftFlow;
    private readonly FlowLayoutPanel _navRightFlow;
    private readonly Panel _workspaceContainer;
    private readonly NavigationFrame _navFrame;

    // Feature modules (4 instant-switching tabs: Soundboard, Library, AI, Settings)
    private readonly SoundboardPanelControl _soundboardControl;
    private readonly LiveMixerPanelControl _mixerControl;
    private readonly LibraryGridControl _libraryControl;
    private readonly AiStudioControl _aiControl;
    private readonly SettingsPanelControl _settingsControl;

    // Quick-drag library inside bottom AutoHide DockPanel
    private readonly GridControl _quickLibraryGrid;
    private readonly GridView _quickLibraryView;
    private Point _quickDragStartPoint;
    private AudioTrack? _quickDragCandidate;

    // Ribbon controls needing state sync
    private readonly BarCheckItem _btnMicToggle;
    private readonly BarCheckItem _btnEffectsToggle;
    private readonly BarButtonItem _btnPanicStop;
    private readonly BarCheckItem _btnSystemTheme;
    private readonly BarCheckItem _btnDarkTheme;
    private readonly BarCheckItem _btnCreamTheme;
    private readonly BarCheckItem _btnCustomAccent;
    private readonly BarButtonItem _btnResetAppearance;
    private readonly BarCheckItem _btnToggleMixerDock;
    private readonly BarCheckItem _btnToggleQuickLibDock;
    private readonly List<(BarCheckItem Item, AccentPreset Preset)> _accentButtons = new();

    // Navigation strip controls
    private readonly SimpleButton _navBtnSoundboard;
    private readonly SimpleButton _navBtnLibrary;
    private readonly SimpleButton _navBtnAi;
    private readonly SimpleButton _navBtnSettings;
    private readonly (SimpleButton Button, string IconKey)[] _navTabs;
    private readonly SimpleButton _navQuickThemeBtn;
    private readonly LabelControl _navLiveStatusPill;
    private int _activePageIndex;

    // Status bar items
    private readonly BarStaticItem _statusCableItem;
    private readonly BarStaticItem _statusPresetItem;
    private readonly BarStaticItem _statusSlotsItem;
    private readonly BarStaticItem _statusThemeItem;
    private readonly BarStaticItem _statusClockItem;
    private readonly System.Windows.Forms.Timer _clockTimer;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private bool _syncingRibbon;
    private readonly string? _smokeCaptureOutputDir;

    public MainStudioRibbonForm(
        ISoundboardService soundboardService,
        IAudioTrackService trackService,
        ICategoryService categoryService,
        IVoicePresetService presetService,
        IAudioEngineService audioEngine,
        IAiAssistantService aiService,
        DevExpressNotificationService notifications,
        StudioUserPreferences preferences,
        string? smokeCaptureOutputDir = null)
    {
        _soundboardService = soundboardService ?? throw new ArgumentNullException(nameof(soundboardService));
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _presetService = presetService ?? throw new ArgumentNullException(nameof(presetService));
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        _smokeCaptureOutputDir = smokeCaptureOutputDir;
        _isSmokeCapture = !string.IsNullOrWhiteSpace(_smokeCaptureOutputDir);

        _notifications.SetHostForm(this);
        if (_isSmokeCapture)
        {
            _notifications.SuppressNotifications = true;
        }

        // Fixed window size, NO resize grip, double-buffered
        Text = "MicBridge Studio — Akıllı Ses Kartı & Soundboard";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        SizeGripStyle = SizeGripStyle.Hide;
        Size = FixedWindowSize;
        MinimumSize = FixedWindowSize;
        MaximumSize = FixedWindowSize;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        DoubleBuffered = true;

        // 1. RibbonControl & RibbonStatusBar (ShowSizeGrip = false)
        _ribbon = new RibbonControl
        {
            Dock = DockStyle.Top,
            RibbonStyle = RibbonControlStyle.Office365,
            ShowApplicationButton = DefaultBoolean.False,
            ShowToolbarCustomizeItem = false,
            ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden,
            AllowMinimizeRibbon = true,
            ShowExpandCollapseButton = DefaultBoolean.True
        };
        Ribbon = _ribbon;

        _statusBar = new RibbonStatusBar(_ribbon)
        {
            Dock = DockStyle.Bottom,
            ShowSizeGrip = false
        };
        StatusBar = _statusBar;

        // Status items
        _statusCableItem = CreateStatusItem("Sanal Kablo: Hazırlanıyor");
        _statusPresetItem = CreateStatusItem("Profil: —");
        _statusSlotsItem = CreateStatusItem("Slotlar: 0 / 12");
        _statusThemeItem = CreateStatusItem("Tema: Obsidian Koyu");
        _statusClockItem = CreateStatusItem(DateTime.Now.ToString("HH:mm:ss"));
        _statusClockItem.Alignment = BarItemLinkAlignment.Right;

        _ribbon.Items.AddRange(new BarItem[]
        {
            _statusCableItem,
            _statusPresetItem,
            _statusSlotsItem,
            _statusThemeItem,
            _statusClockItem
        });
        _statusBar.ItemLinks.Add(_statusCableItem);
        _statusBar.ItemLinks.Add(_statusPresetItem);
        _statusBar.ItemLinks.Add(_statusSlotsItem);
        _statusBar.ItemLinks.Add(_statusThemeItem);
        _statusBar.ItemLinks.Add(_statusClockItem);

        // 2. Build Ribbon pages & items
        BuildRibbon(
            out _btnMicToggle,
            out _btnEffectsToggle,
            out _btnPanicStop,
            out _btnSystemTheme,
            out _btnDarkTheme,
            out _btnCreamTheme,
            out _btnCustomAccent,
            out _btnResetAppearance,
            out _btnToggleMixerDock,
            out _btnToggleQuickLibDock);

        // 3. Instantiate feature modules (4 primary screens + right Live Mixer)
        _soundboardControl = new SoundboardPanelControl(
            _soundboardService,
            _trackService,
            _categoryService,
            _audioEngine,
            _notifications);

        _mixerControl = new LiveMixerPanelControl(
            _audioEngine,
            _presetService,
            _trackService,
            _notifications,
            _preferences,
            persistPreferences: !_isSmokeCapture);

        _libraryControl = new LibraryGridControl(
            _trackService,
            _categoryService,
            _audioEngine,
            _aiService,
            _notifications);

        _aiControl = new AiStudioControl(
            _aiService,
            _presetService,
            _trackService,
            _categoryService,
            _audioEngine,
            _notifications);

        _settingsControl = new SettingsPanelControl(
            ApplyAndPersistTheme,
            ResetAppearanceToDefaults,
            _notifications);

        // 4. Mobile-style Navigation Switcher Strip
        _navStripPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 48,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 8, 14, 8)
        };

        _navLeftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        _navBtnSoundboard = CreateNavTabButton("Soundboard", 0);
        _navBtnLibrary = CreateNavTabButton("Kütüphane", 1);
        _navBtnAi = CreateNavTabButton("AI Asistanı", 2);
        _navBtnSettings = CreateNavTabButton("Ayarlar", 3);

        _navTabs = new[]
        {
            (_navBtnSoundboard, "soundboard"),
            (_navBtnLibrary, "library"),
            (_navBtnAi, "ai"),
            (_navBtnSettings, "settings")
        };

        _navLeftFlow.Controls.Add(_navBtnSoundboard);
        _navLeftFlow.Controls.Add(_navBtnLibrary);
        _navLeftFlow.Controls.Add(_navBtnAi);
        _navLeftFlow.Controls.Add(_navBtnSettings);

        _navRightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        _navQuickThemeBtn = new SimpleButton
        {
            Text = "Yumuşak Krem",
            Width = 142,
            Height = 32,
            Margin = new Padding(8, 0, 0, 0),
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 6,
                SvgImageSize = new Size(15, 15)
            }
        };
        _navQuickThemeBtn.Appearance.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        _navQuickThemeBtn.Appearance.Options.UseFont = true;
        _navQuickThemeBtn.Click += (_, _) => ToggleThemeMode();

        _navLiveStatusPill = new LabelControl
        {
            Text = "● MİK AÇIK  ·  DSP AKTİF",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 1, 0, 0)
        };
        _navLiveStatusPill.Appearance.Font = new Font("Consolas", 8f, FontStyle.Bold);
        _navLiveStatusPill.Appearance.Options.UseFont = true;

        _navRightFlow.Controls.Add(_navQuickThemeBtn);
        _navRightFlow.Controls.Add(_navLiveStatusPill);

        _navStripPanel.Controls.Add(_navLeftFlow);
        _navStripPanel.Controls.Add(_navRightFlow);

        // 5. Instant-switch NavigationFrame hosting the 4 studio views (ZERO transition delay!)
        _navFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False
        };
        AddNavigationPage(_soundboardControl, "pageSoundboard");
        AddNavigationPage(_libraryControl, "pageLibrary");
        AddNavigationPage(_aiControl, "pageAi");
        AddNavigationPage(_settingsControl, "pageSettings");

        // Center content wrapper
        _workspaceContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0)
        };
        _workspaceContainer.Controls.Add(_navFrame);
        _workspaceContainer.Controls.Add(_navStripPanel);

        // 6. Quick-Library draggable strip (inside bottom AutoHide DockPanel)
        _quickLibraryGrid = new GridControl { Dock = DockStyle.Fill };
        _quickLibraryView = new GridView(_quickLibraryGrid);
        _quickLibraryGrid.MainView = _quickLibraryView;
        _quickLibraryGrid.ViewCollection.Add(_quickLibraryView);
        ConfigureQuickLibraryGrid();

        // 7. DockManager with right LiveMixer DockPanel + bottom AutoHide Quick Library DockPanel
        _dockManager = new DockManager(this)
        {
            TopZIndexControls = { "DevExpress.XtraBars.BarDockControl", "DevExpress.XtraBars.StandaloneBarDockControl", "DevExpress.XtraBars.Ribbon.RibbonControl", "DevExpress.XtraBars.Ribbon.RibbonStatusBar" }
        };

        _mixerDockPanel = _dockManager.AddPanel(DockingStyle.Right);
        _mixerDockPanel.Text = "Canlı Mikser & DSP";
        _mixerDockPanel.Width = 336;
        _mixerDockPanel.Options.ShowCloseButton = true;
        _mixerDockPanel.Options.AllowFloating = false;
        _mixerDockPanel.ControlContainer.Controls.Add(_mixerControl);

        _quickLibraryDockPanel = _dockManager.AddPanel(DockingStyle.Bottom);
        _quickLibraryDockPanel.Text = "Hızlı Kütüphane (Soundboard'a Sürükle & Bırak)";
        _quickLibraryDockPanel.Height = 190;
        _quickLibraryDockPanel.Options.ShowCloseButton = true;
        _quickLibraryDockPanel.Options.AllowFloating = false;
        _quickLibraryDockPanel.ControlContainer.Controls.Add(_quickLibraryGrid);
        _quickLibraryDockPanel.Visibility = DockVisibility.AutoHide;

        _dockManager.VisibilityChanged += (_, _) => SyncDockToggleItems();

        // Add primary containers to form in correct Z-order
        Controls.Add(_workspaceContainer);
        Controls.Add(_ribbon);
        Controls.Add(_statusBar);

        // 8. Wire cross-module events
        _soundboardControl.SoundboardChanged += (_, _) => UpdateStatusBarAndPills();

        _mixerControl.MixerStateChanged += (_, _) =>
        {
            SyncRibbonStates();
            UpdateStatusBarAndPills();
        };

        _libraryControl.LibraryChanged += async (_, _) =>
        {
            await RefreshQuickLibraryAsync();
            await _soundboardControl.RefreshDataAsync();
            await _aiControl.RefreshDataAsync();
            await _mixerControl.RefreshMicCueTracksAsync();
            UpdateStatusBarAndPills();
        };

        _libraryControl.TrackAssignToSlotRequested += async (_, track) =>
        {
            NavigateToPage(0);
            await _soundboardControl.AssignTrackToSlotWithDialogAsync(track);
            UpdateStatusBarAndPills();
        };

        _aiControl.PresetApplied += async (_, preset) =>
        {
            await _mixerControl.RefreshPresetsAsync();
            _mixerControl.SelectPreset(preset);
            UpdateStatusBarAndPills();
        };

        // 9. Clock timer & Windows system theme change listener
        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _clockTimer.Tick += (_, _) => _statusClockItem.Caption = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Start();

        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemUserPreferenceChanged;
        Shown += OnFormShown;
    }

    private void BuildRibbon(
        out BarCheckItem micToggle,
        out BarCheckItem effectsToggle,
        out BarButtonItem panicStop,
        out BarCheckItem systemTheme,
        out BarCheckItem darkTheme,
        out BarCheckItem creamTheme,
        out BarCheckItem customAccent,
        out BarButtonItem resetAppearance,
        out BarCheckItem mixerDockToggle,
        out BarCheckItem quickLibDockToggle)
    {
        // --- Page 1: Canlı Stüdyo ---
        var pageLive = new RibbonPage("Canlı Stüdyo");
        var grpLiveControl = new RibbonPageGroup("Canlı Kontrol");
        var grpAppearance = new RibbonPageGroup("Tema && Vurgu Rengi");
        var grpPanels = new RibbonPageGroup("Stüdyo Panelleri");

        micToggle = CreateRibbonCheck("Mikrofon Açık", "mic", checkedState: true);
        micToggle.CheckedChanged += (_, _) =>
        {
            if (_syncingRibbon) return;
            _mixerControl.SetMicMuted(!_btnMicToggle.Checked, playCueSound: true);
        };

        effectsToggle = CreateRibbonCheck("Efektler (EQ/Gate)", "effects", checkedState: true);
        effectsToggle.CheckedChanged += (_, _) =>
        {
            if (_syncingRibbon) return;
            _audioEngine.AreEffectsEnabled = _btnEffectsToggle.Checked;
            _mixerControl.SyncFromEngine();
            SyncRibbonStates();
            UpdateStatusBarAndPills();
        };

        panicStop = CreateRibbonButton("Tümünü Durdur", "panic", _palette.Danger);
        panicStop.ItemClick += async (_, _) => await _soundboardControl.StopAllAsync();

        grpLiveControl.ItemLinks.Add(micToggle);
        grpLiveControl.ItemLinks.Add(effectsToggle);
        grpLiveControl.ItemLinks.Add(panicStop);

        systemTheme = CreateRibbonCheck("Sistem", "system", checkedState: StudioThemeManager.CurrentMode == StudioThemeMode.System);
        systemTheme.ItemClick += (_, _) => ApplyAndPersistTheme(StudioThemeMode.System, StudioThemeManager.CurrentAccentHex);

        darkTheme = CreateRibbonCheck("Obsidian Koyu", "moon", checkedState: StudioThemeManager.CurrentMode == StudioThemeMode.Dark);
        darkTheme.ItemClick += (_, _) => ApplyAndPersistTheme(StudioThemeMode.Dark, StudioThemeManager.CurrentAccentHex);

        creamTheme = CreateRibbonCheck("Yumuşak Krem", "sun", checkedState: StudioThemeManager.CurrentMode == StudioThemeMode.WarmCream);
        creamTheme.ItemClick += (_, _) => ApplyAndPersistTheme(StudioThemeMode.WarmCream, StudioThemeManager.CurrentAccentHex);

        grpAppearance.ItemLinks.Add(systemTheme);
        grpAppearance.ItemLinks.Add(darkTheme);
        grpAppearance.ItemLinks.Add(creamTheme);

        // 6 universally clear everyday preset accent swatches with bold filled color circles
        var firstAccent = true;
        foreach (var preset in StudioPaletteTokens.PresetAccents)
        {
            var presetCopy = preset;
            var isSelected = string.Equals(StudioThemeManager.CurrentAccentHex, presetCopy.Hex, StringComparison.OrdinalIgnoreCase);
            var swatchItem = new BarCheckItem(_ribbon.Manager)
            {
                Caption = presetCopy.DisplayName,
                Checked = isSelected,
                RibbonStyle = RibbonItemStyles.SmallWithText,
                Tag = $"accent:{presetCopy.Key}"
            };
            swatchItem.ImageOptions.SvgImage = StudioSvgIcons.GetAccentSwatch(
                StudioThemeManager.Hex(presetCopy.Hex),
                isSelected,
                _palette);
            swatchItem.ImageOptions.SvgImageSize = new Size(18, 18);
            swatchItem.ItemClick += (_, _) =>
            {
                if (_syncingRibbon) return;
                ApplyAndPersistTheme(StudioThemeManager.CurrentMode, presetCopy.Hex);
            };

            _ribbon.Items.Add(swatchItem);
            _accentButtons.Add((swatchItem, presetCopy));

            var link = grpAppearance.ItemLinks.Add(swatchItem);
            if (firstAccent)
            {
                link.BeginGroup = true;
                firstAccent = false;
            }
        }

        customAccent = new BarCheckItem(_ribbon.Manager)
        {
            Caption = "Özel Renk...",
            Checked = StudioThemeManager.IsCustomAccent,
            RibbonStyle = RibbonItemStyles.SmallWithText,
            Tag = "accent:custom"
        };
        customAccent.ImageOptions.SvgImageSize = new Size(18, 18);
        customAccent.ItemClick += (_, _) =>
        {
            if (_syncingRibbon) return;
            ShowCustomAccentPickerDialog();
        };
        _ribbon.Items.Add(customAccent);

        resetAppearance = CreateRibbonButton("Varsayılan", "reset", style: RibbonItemStyles.SmallWithText);
        resetAppearance.ItemClick += (_, _) => ResetAppearanceToDefaults();

        var customLink = grpAppearance.ItemLinks.Add(customAccent);
        customLink.BeginGroup = true;
        grpAppearance.ItemLinks.Add(resetAppearance);

        mixerDockToggle = CreateRibbonCheck("Canlı Mikser", "cable", checkedState: true);
        mixerDockToggle.CheckedChanged += (_, _) =>
        {
            if (_syncingRibbon) return;
            _mixerDockPanel.Visibility = _btnToggleMixerDock.Checked
                ? DockVisibility.Visible
                : DockVisibility.Hidden;
        };

        quickLibDockToggle = CreateRibbonCheck("Hızlı Kütüphane", "library", checkedState: false);
        quickLibDockToggle.CheckedChanged += (_, _) =>
        {
            if (_syncingRibbon) return;
            _quickLibraryDockPanel.Visibility = _btnToggleQuickLibDock.Checked
                ? DockVisibility.Visible
                : DockVisibility.AutoHide;
        };

        grpPanels.ItemLinks.Add(mixerDockToggle);
        grpPanels.ItemLinks.Add(quickLibDockToggle);

        pageLive.Groups.AddRange(new[] { grpLiveControl, grpAppearance, grpPanels });

        // --- Page 2: Soundboard ---
        var pageSoundboard = new RibbonPage("Soundboard");
        var grpSoundboard = new RibbonPageGroup("12-Pad Stream Deck");

        var btnShowBoard = CreateRibbonButton("12 Pad Görünümü", "soundboard");
        btnShowBoard.ItemClick += (_, _) => NavigateToPage(0);

        var btnEditSlot = CreateRibbonButton("Slotu Düzenle", "edit");
        btnEditSlot.ItemClick += async (_, _) =>
        {
            NavigateToPage(0);
            await _soundboardControl.EditSelectedSlotAsync();
        };

        var btnBoardStop = CreateRibbonButton("Tümünü Durdur", "panic", _palette.Danger);
        btnBoardStop.ItemClick += async (_, _) => await _soundboardControl.StopAllAsync();

        var btnBoardRefresh = CreateRibbonButton("Yenile", "settings");
        btnBoardRefresh.ItemClick += async (_, _) =>
        {
            await _soundboardControl.RefreshDataAsync();
            _notifications.ShowInfo("Soundboard Yenilendi", "12 pad veritabanından güncellendi.");
        };

        grpSoundboard.ItemLinks.Add(btnShowBoard);
        grpSoundboard.ItemLinks.Add(btnEditSlot);
        grpSoundboard.ItemLinks.Add(btnBoardStop);
        grpSoundboard.ItemLinks.Add(btnBoardRefresh);
        pageSoundboard.Groups.Add(grpSoundboard);

        // --- Page 3: Kütüphane ---
        var pageLibrary = new RibbonPage("Kütüphane");
        var grpLibCrud = new RibbonPageGroup("Ses Kayıtları");
        var grpLibExport = new RibbonPageGroup("Dışa Aktar");

        var btnOpenLib = CreateRibbonButton("Kütüphane", "library");
        btnOpenLib.ItemClick += (_, _) => NavigateToPage(1);

        var btnAddTrack = CreateRibbonButton("Yeni Ses Ekle", "plus");
        btnAddTrack.ItemClick += async (_, _) =>
        {
            NavigateToPage(1);
            await _libraryControl.ShowAddTrackDialogAsync();
        };

        var btnManageCats = CreateRibbonButton("Kategoriler", "settings");
        btnManageCats.ItemClick += async (_, _) =>
        {
            NavigateToPage(1);
            await _libraryControl.ShowCategoryManagerAsync();
        };

        var btnExportExcel = CreateRibbonButton("Excel Aktar", "export");
        btnExportExcel.ItemClick += (_, _) =>
        {
            NavigateToPage(1);
            _libraryControl.ExportToExcel();
        };

        var btnExportPdf = CreateRibbonButton("PDF Aktar", "report");
        btnExportPdf.ItemClick += (_, _) =>
        {
            NavigateToPage(1);
            _libraryControl.ExportToPdf();
        };

        grpLibCrud.ItemLinks.Add(btnOpenLib);
        grpLibCrud.ItemLinks.Add(btnAddTrack);
        grpLibCrud.ItemLinks.Add(btnManageCats);
        grpLibExport.ItemLinks.Add(btnExportExcel);
        grpLibExport.ItemLinks.Add(btnExportPdf);
        pageLibrary.Groups.AddRange(new[] { grpLibCrud, grpLibExport });

        // --- Page 4: AI Asistanı ---
        var pageAi = new RibbonPage("AI Asistanı");
        var grpAi = new RibbonPageGroup("Google Gemini AI");

        var btnAiPreset = CreateRibbonButton("Akıllı Preset Üret", "ai");
        btnAiPreset.ItemClick += (_, _) => NavigateToPage(2);

        var btnAiSearch = CreateRibbonButton("Doğal Dil Ses Ara", "search");
        btnAiSearch.ItemClick += (_, _) => NavigateToPage(2);

        var btnAiTag = CreateRibbonButton("Etiket Önerici", "sparkle");
        btnAiTag.ItemClick += (_, _) => NavigateToPage(2);

        grpAi.ItemLinks.Add(btnAiPreset);
        grpAi.ItemLinks.Add(btnAiSearch);
        grpAi.ItemLinks.Add(btnAiTag);
        pageAi.Groups.Add(grpAi);

        // --- Page 5: Raporlar (On-demand XtraReport without heavy Analytics page) ---
        var pageReports = new RibbonPage("Raporlar");
        var grpReports = new RibbonPageGroup("Kullanım Raporu (XtraReport)");

        var btnReportPreview = CreateRibbonButton("Kullanım Raporu Önizle", "report");
        btnReportPreview.ItemClick += async (_, _) => await ShowUsageReportPreviewAsync();

        var btnReportPdf = CreateRibbonButton("Raporu PDF Kaydet", "export");
        btnReportPdf.ItemClick += async (_, _) => await ExportUsageReportPdfAsync();

        grpReports.ItemLinks.Add(btnReportPreview);
        grpReports.ItemLinks.Add(btnReportPdf);
        pageReports.Groups.Add(grpReports);

        // --- Page 6: Ayarlar (Android Settings Appearance Parity) ---
        var pageSettings = new RibbonPage("Ayarlar");
        var grpSettings = new RibbonPageGroup("Görünüm && Tema Ayarları");

        var btnOpenSettings = CreateRibbonButton("Görünüm Ayarları", "settings");
        btnOpenSettings.ItemClick += (_, _) => NavigateToPage(3);

        var btnSettingsCustomAccent = CreateRibbonButton("Özel Vurgu Rengi", "palette");
        btnSettingsCustomAccent.ItemClick += (_, _) => ShowCustomAccentPickerDialog();

        var btnSettingsReset = CreateRibbonButton("Varsayılana Sıfırla", "reset");
        btnSettingsReset.ItemClick += (_, _) => ResetAppearanceToDefaults();

        grpSettings.ItemLinks.Add(btnOpenSettings);
        grpSettings.ItemLinks.Add(btnSettingsCustomAccent);
        grpSettings.ItemLinks.Add(btnSettingsReset);
        pageSettings.Groups.Add(grpSettings);

        _ribbon.Pages.AddRange(new[] { pageLive, pageSoundboard, pageLibrary, pageAi, pageReports, pageSettings });
    }

    private async Task<StudioUsageReport> BuildUsageReportAsync()
    {
        var stats = await _trackService.GetStatisticsAsync(topCount: 10);
        var tracks = await _trackService.GetAllAsync();
        var slots = await _soundboardService.GetAllSlotsAsync();
        return new StudioUsageReport(stats, tracks, slots);
    }

    private async Task ShowUsageReportPreviewAsync()
    {
        try
        {
            using var report = await BuildUsageReportAsync();
            using var printTool = new ReportPrintTool(report);
            printTool.ShowPreviewDialog();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Rapor Önizleme Hatası", ex.Message);
        }
    }

    private async Task ExportUsageReportPdfAsync()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Stüdyo Kullanım Raporunu PDF Olarak Kaydet",
            Filter = "PDF Dosyası (*.pdf)|*.pdf",
            FileName = $"MicBridge_Studio_Rapor_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var report = await BuildUsageReportAsync();
            report.ExportToPdf(dialog.FileName);
            _notifications.ShowSuccess("PDF Raporu Oluşturuldu", $"Rapor kaydedildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("PDF Rapor Hatası", ex.Message);
        }
    }

    private BarButtonItem CreateRibbonButton(
        string caption,
        string iconKey,
        Color? iconColor = null,
        RibbonItemStyles style = RibbonItemStyles.Large)
    {
        var item = new BarButtonItem(_ribbon.Manager, caption)
        {
            RibbonStyle = style,
            Tag = iconKey
        };
        var color = iconColor ?? _palette.Text;
        item.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, color);
        item.ImageOptions.SvgImageSize = style == RibbonItemStyles.Large ? new Size(24, 24) : new Size(16, 16);
        _ribbon.Items.Add(item);
        return item;
    }

    private BarCheckItem CreateRibbonCheck(string caption, string iconKey, bool checkedState)
    {
        var item = new BarCheckItem(_ribbon.Manager)
        {
            Caption = caption,
            Checked = checkedState,
            RibbonStyle = RibbonItemStyles.Large,
            Tag = iconKey
        };
        item.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, _palette.Accent);
        item.ImageOptions.SvgImageSize = new Size(24, 24);
        _ribbon.Items.Add(item);
        return item;
    }

    private BarStaticItem CreateStatusItem(string caption) =>
        new()
        {
            Caption = caption,
            Border = BorderStyles.NoBorder
        };

    private SimpleButton CreateNavTabButton(string caption, int pageIndex)
    {
        var navFont = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
        var btn = new SimpleButton
        {
            Text = caption,
            Height = 32,
            Width = Math.Max(128, TextRenderer.MeasureText(caption, navFont).Width + 52),
            Margin = new Padding(0, 0, 8, 0),
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 6,
                SvgImageSize = new Size(16, 16)
            }
        };
        btn.Appearance.Font = navFont;
        btn.Appearance.Options.UseFont = true;
        btn.Click += (_, _) => NavigateToPage(pageIndex);
        return btn;
    }

    private void AddNavigationPage(Control content, string name)
    {
        var page = new NavigationPage { Name = name };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        _navFrame.Pages.Add(page);
    }

    private void ConfigureQuickLibraryGrid()
    {
        _quickLibraryView.OptionsBehavior.Editable = false;
        _quickLibraryView.OptionsView.ShowGroupPanel = false;
        _quickLibraryView.OptionsFind.AlwaysVisible = true;
        _quickLibraryView.OptionsFind.FindNullPrompt = "Sürüklemek için ses ara...";
        _quickLibraryView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _quickLibraryView.RowHeight = 30;

        _quickLibraryView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(AudioTrack.Title), Caption = "Ses Adı (Soundboard Slotuna Sürükle)", Visible = true, Width = 240 },
            new GridColumn { FieldName = "Category.Name", Caption = "Kategori", Visible = true, Width = 140 },
            new GridColumn { FieldName = nameof(AudioTrack.Format), Caption = "Format", Visible = true, Width = 70 },
            new GridColumn { FieldName = nameof(AudioTrack.Tags), Caption = "Etiketler", Visible = true, Width = 220 }
        });

        _quickLibraryGrid.MouseDown += OnQuickLibraryMouseDown;
        _quickLibraryGrid.MouseMove += OnQuickLibraryMouseMove;
    }

    private void OnQuickLibraryMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            _quickDragCandidate = null;
            return;
        }

        var hit = _quickLibraryView.CalcHitInfo(e.Location);
        if (hit.InRow && hit.RowHandle >= 0)
        {
            _quickDragStartPoint = e.Location;
            _quickDragCandidate = _quickLibraryView.GetRow(hit.RowHandle) as AudioTrack;
        }
        else
        {
            _quickDragCandidate = null;
        }
    }

    private void OnQuickLibraryMouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _quickDragCandidate is null)
        {
            return;
        }

        var dx = Math.Abs(e.X - _quickDragStartPoint.X);
        var dy = Math.Abs(e.Y - _quickDragStartPoint.Y);
        if (dx >= SystemInformation.DragSize.Width / 2 || dy >= SystemInformation.DragSize.Height / 2)
        {
            var track = _quickDragCandidate;
            _quickDragCandidate = null;
            _quickLibraryGrid.DoDragDrop(track, DragDropEffects.Copy);
        }
    }

    private async void OnFormShown(object? sender, EventArgs e)
    {
        Shown -= OnFormShown;

        try
        {
            await LoadAllStudioDataSequentiallyAsync();

            if (!string.IsNullOrWhiteSpace(_smokeCaptureOutputDir))
            {
                await RunSmokeCaptureAsync(_smokeCaptureOutputDir);
                Close();
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Başlatma Hatası", ex.Message);
            if (!string.IsNullOrWhiteSpace(_smokeCaptureOutputDir))
            {
                Environment.ExitCode = 1;
                Close();
            }
        }
    }

    private async Task LoadAllStudioDataSequentiallyAsync()
    {
        // Sequential awaits keep scoped EF Core AppDbContext strictly single-threaded.
        await _soundboardControl.RefreshDataAsync();
        await _mixerControl.RefreshDataAsync();
        await _libraryControl.RefreshDataAsync();
        await _aiControl.RefreshDataAsync();
        await RefreshQuickLibraryAsync();

        _activePageIndex = 0;
        _navFrame.SelectedPageIndex = 0;
        StyleNavigationStrip();
        SyncRibbonStates();
        UpdateStatusBarAndPills();
    }

    private async Task RefreshQuickLibraryAsync()
    {
        var tracks = await _trackService.GetAllAsync();
        _quickLibraryGrid.DataSource = tracks.ToList();
        _quickLibraryView.RefreshData();
    }

    /// <summary>
    /// Instant zero-lag page switch: updates only the previous and newly active tab button
    /// without animation delays, DB reloads, or full-form restyling.
    /// </summary>
    public void NavigateToPage(int index)
    {
        if (index < 0 || index >= _navFrame.Pages.Count || index == _activePageIndex)
        {
            return;
        }

        var previousIndex = _activePageIndex;
        _activePageIndex = index;

        _navStripPanel.SuspendLayout();
        try
        {
            StyleSingleNavButton(previousIndex, isActive: false);
            StyleSingleNavButton(index, isActive: true);
            _navFrame.SelectedPageIndex = index;
        }
        finally
        {
            _navStripPanel.ResumeLayout(false);
        }
    }

    private void ApplyAndPersistTheme(StudioThemeMode mode, string? accentHex)
    {
        StudioThemeManager.ApplyTheme(mode, accentHex);

        if (!_isSmokeCapture)
        {
            _preferences.ThemeMode = StudioThemeManager.CurrentMode;
            _preferences.AccentHex = StudioThemeManager.CurrentAccentHex;
            StudioUserPreferences.Save(_preferences);
        }
    }

    private void ResetAppearanceToDefaults()
    {
        _preferences.ResetAppearanceToDefaults();
        ApplyAndPersistTheme(_preferences.ThemeMode, _preferences.AccentHex);
    }

    private void ShowCustomAccentPickerDialog()
    {
        using var dialog = new ColorDialog
        {
            AllowFullOpen = true,
            FullOpen = true,
            SolidColorOnly = true,
            Color = StudioThemeManager.Hex(StudioThemeManager.CurrentAccentHex)
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ApplyAndPersistTheme(StudioThemeManager.CurrentMode, StudioPaletteTokens.ToHex(dialog.Color));
        }
        else
        {
            SyncRibbonStates();
        }
    }

    private void OnSystemUserPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category != Microsoft.Win32.UserPreferenceCategory.General || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke((Action)(() => StudioThemeManager.RefreshSystemThemeIfNeeded()));
        }
        catch
        {
            // Ignore if form is closing.
        }
    }

    private void ToggleThemeMode()
    {
        var nextMode = StudioThemeManager.ResolvedMode == StudioThemeMode.Dark
            ? StudioThemeMode.WarmCream
            : StudioThemeMode.Dark;
        ApplyAndPersistTheme(nextMode, StudioThemeManager.CurrentAccentHex);
    }

    public override void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        SuspendLayout();
        try
        {
            base.ApplyTheme(_palette);

            StudioThemeManager.StyleChrome(_ribbon, _statusBar, _dockManager, _palette);

            _workspaceContainer.BackColor = _palette.Background;
            _navLeftFlow.BackColor = _palette.Surface;
            _navRightFlow.BackColor = _palette.Surface;

            _navStripPanel.Appearance.BackColor = _palette.Surface;
            _navStripPanel.Appearance.BorderColor = _palette.Border;
            _navStripPanel.Appearance.Options.UseBackColor = true;
            _navStripPanel.Appearance.Options.UseBorderColor = true;

            _navFrame.Appearance.BackColor = _palette.Background;
            _navFrame.Appearance.Options.UseBackColor = true;

            _soundboardControl.ApplyTheme(_palette);
            _mixerControl.ApplyTheme(_palette);
            _libraryControl.ApplyTheme(_palette);
            _aiControl.ApplyTheme(_palette);
            _settingsControl.ApplyTheme(_palette);

            StudioThemeManager.StyleGridView(_quickLibraryView, _palette);

            RefreshRibbonIcons();
            StyleNavigationStrip();
            SyncRibbonStates();
            UpdateStatusBarAndPills();
        }
        finally
        {
            ResumeLayout(true);
            Invalidate(true);
        }
    }

    private void RefreshRibbonIcons()
    {
        foreach (BarItem item in _ribbon.Items)
        {
            if (item.Tag is not string iconKey)
            {
                continue;
            }

            if (iconKey.StartsWith("accent:", StringComparison.Ordinal))
            {
                continue;
            }

            if (item == _btnPanicStop || iconKey == "panic")
            {
                item.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, _palette.Danger);
                continue;
            }

            var color = item is BarCheckItem check && check.Checked ? _palette.Accent : _palette.Text;
            item.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, color);
        }

        RefreshAccentSwatches();
    }

    private void RefreshAccentSwatches()
    {
        var currentHex = StudioThemeManager.CurrentAccentHex;
        var matchedPreset = StudioPaletteTokens.PresetFor(currentHex);

        foreach (var (item, preset) in _accentButtons)
        {
            var isSelected = matchedPreset is not null &&
                string.Equals(matchedPreset.Hex, preset.Hex, StringComparison.OrdinalIgnoreCase);
            item.Checked = isSelected;
            item.ImageOptions.SvgImage = StudioSvgIcons.GetAccentSwatch(
                StudioThemeManager.Hex(preset.Hex),
                isSelected,
                _palette);
        }

        var isCustom = matchedPreset is null;
        _btnCustomAccent.Checked = isCustom;
        _btnCustomAccent.Caption = isCustom ? $"Özel ({currentHex})" : "Özel Renk...";
        _btnCustomAccent.ImageOptions.SvgImage = isCustom
            ? StudioSvgIcons.GetAccentSwatch(StudioThemeManager.Hex(currentHex), isSelected: true, _palette)
            : StudioSvgIcons.Get("palette", _palette.Text);
    }

    private void StyleSingleNavButton(int idx, bool isActive)
    {
        if (idx < 0 || idx >= _navTabs.Length)
        {
            return;
        }

        var (btn, iconKey) = _navTabs[idx];
        StudioThemeManager.StyleButton(btn, _palette, isPrimary: isActive);
        var iconColor = isActive
            ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent)
            : _palette.Secondary;
        btn.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, iconColor);
    }

    private void StyleNavigationStrip()
    {
        for (var i = 0; i < _navTabs.Length; i++)
        {
            StyleSingleNavButton(i, i == _activePageIndex);
        }

        var isDark = StudioThemeManager.ResolvedMode == StudioThemeMode.Dark;
        _navQuickThemeBtn.Text = isDark ? "Yumuşak Krem" : "Obsidian Koyu";
        StudioThemeManager.StyleButton(_navQuickThemeBtn, _palette);
        _navQuickThemeBtn.ImageOptions.SvgImage = StudioSvgIcons.Get(isDark ? "sun" : "moon", _palette.Accent);
    }

    private void SyncRibbonStates()
    {
        _syncingRibbon = true;
        try
        {
            _btnMicToggle.Checked = !_audioEngine.IsMicMuted;
            _btnMicToggle.Caption = _audioEngine.IsMicMuted ? "Mikrofon SESSİZ" : "Mikrofon Açık";
            _btnMicToggle.ImageOptions.SvgImage = StudioSvgIcons.Get(
                _audioEngine.IsMicMuted ? "mic_off" : "mic",
                _audioEngine.IsMicMuted ? _palette.Amber : _palette.Accent);

            _btnEffectsToggle.Checked = _audioEngine.AreEffectsEnabled;
            _btnEffectsToggle.Caption = _audioEngine.AreEffectsEnabled ? "Efektler Aktif" : "Efektler Bypass";
            _btnEffectsToggle.ImageOptions.SvgImage = StudioSvgIcons.Get(
                "effects",
                _audioEngine.AreEffectsEnabled ? _palette.Accent : _palette.Muted);

            _btnSystemTheme.Checked = StudioThemeManager.CurrentMode == StudioThemeMode.System;
            _btnSystemTheme.ImageOptions.SvgImage = StudioSvgIcons.Get("system", _btnSystemTheme.Checked ? _palette.Accent : _palette.Text);

            _btnDarkTheme.Checked = StudioThemeManager.CurrentMode == StudioThemeMode.Dark;
            _btnDarkTheme.ImageOptions.SvgImage = StudioSvgIcons.Get("moon", _btnDarkTheme.Checked ? _palette.Accent : _palette.Text);

            _btnCreamTheme.Checked = StudioThemeManager.CurrentMode == StudioThemeMode.WarmCream;
            _btnCreamTheme.ImageOptions.SvgImage = StudioSvgIcons.Get("sun", _btnCreamTheme.Checked ? _palette.Accent : _palette.Text);

            RefreshAccentSwatches();
            SyncDockToggleItems();
        }
        finally
        {
            _syncingRibbon = false;
        }
    }

    private void SyncDockToggleItems()
    {
        var prev = _syncingRibbon;
        _syncingRibbon = true;
        try
        {
            _btnToggleMixerDock.Checked = _mixerDockPanel.Visibility == DockVisibility.Visible;
            _btnToggleQuickLibDock.Checked = _quickLibraryDockPanel.Visibility == DockVisibility.Visible;
        }
        finally
        {
            _syncingRibbon = prev;
        }
    }

    private void UpdateStatusBarAndPills()
    {
        var cableText = _audioEngine.IsVirtualCableActive
            ? $"Sanal Kablo: {_audioEngine.SelectedOutputDevice?.Name}"
            : $"Çıkış: {_audioEngine.SelectedOutputDevice?.Name ?? "Varsayılan"}";

        _statusCableItem.Caption = cableText;
        _statusPresetItem.Caption = $"Profil: {_audioEngine.ActivePreset?.PresetName ?? "Doğal Stüdyo"}";
        _statusSlotsItem.Caption = $"Soundboard: {_soundboardControl.AssignedSlotCount} / 12 Slot";
        var themeCaption = StudioThemeManager.CurrentMode switch
        {
            StudioThemeMode.System => $"Sistem ({(StudioThemeManager.ResolvedMode == StudioThemeMode.Dark ? "Obsidian Koyu" : "Yumuşak Krem")})",
            StudioThemeMode.WarmCream => "Yumuşak Krem",
            _ => "Obsidian Koyu"
        };
        var accentLabel = StudioPaletteTokens.PresetFor(StudioThemeManager.CurrentAccentHex)?.DisplayName
            ?? StudioThemeManager.CurrentAccentHex;
        _statusThemeItem.Caption = $"Tema: {themeCaption} · {accentLabel}";

        var micLabel = _audioEngine.IsMicMuted ? "MİK SESSİZ" : "MİK AÇIK";
        var fxLabel = _audioEngine.AreEffectsEnabled ? "DSP AKTİF" : "DSP BYPASS";
        _navLiveStatusPill.Text = $"● {micLabel}  ·  {fxLabel}";

        var pillFg = _audioEngine.IsMicMuted ? _palette.Amber : _palette.Accent;
        var pillBg = _audioEngine.IsMicMuted
            ? StudioPaletteTokens.Blend(_palette.Amber, _palette.Surface2, 0.20)
            : _palette.AccentSurfaceTint(0.18);
        var pillBorder = StudioPaletteTokens.Blend(pillFg, _palette.Border, 0.35);
        StudioThemeManager.StylePillLabel(
            _navLiveStatusPill,
            pillBg,
            pillFg,
            pillBorder,
            StudioShapeTokens.PillCornerRadiusPx);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var keyCode = keyData & Keys.KeyCode;

        if (keyCode >= Keys.F1 && keyCode <= Keys.F12 && (keyData & Keys.Modifiers) == Keys.None)
        {
            var slotNumber = (int)(keyCode - Keys.F1) + 1;
            _ = _soundboardControl.TriggerSlotByHotkeyAsync(slotNumber);
            return true;
        }

        if (keyCode == Keys.Escape && ActiveControl is not TextBoxBase)
        {
            _ = _soundboardControl.StopAllAsync();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// Captures full-window studio screenshots across the 3 active pages, both themes, and preset accents for visual QA.
    /// </summary>
    public async Task RunSmokeCaptureAsync(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        _notifications.SuppressNotifications = true;

        Size = FixedWindowSize;
        CenterToScreen();
        Activate();

        await CaptureViewAsync(0, StudioThemeMode.Dark, "#10B981", Path.Combine(outputDir, "01_dark_soundboard.png"));
        await CaptureViewAsync(0, StudioThemeMode.WarmCream, "#10B981", Path.Combine(outputDir, "02_cream_soundboard.png"));
        await CaptureViewAsync(0, StudioThemeMode.WarmCream, "#2563EB", Path.Combine(outputDir, "03_cream_soundboard_blue.png"));
        await CaptureViewAsync(1, StudioThemeMode.WarmCream, "#10B981", Path.Combine(outputDir, "04_cream_library.png"));
        await CaptureViewAsync(2, StudioThemeMode.WarmCream, "#10B981", Path.Combine(outputDir, "05_cream_ai.png"));
        await CaptureViewAsync(2, StudioThemeMode.Dark, "#10B981", Path.Combine(outputDir, "06_dark_ai.png"));
    }

    private async Task CaptureViewAsync(int pageIndex, StudioThemeMode mode, string accentHex, string filePath)
    {
        if (StudioThemeManager.CurrentMode != mode ||
            !string.Equals(StudioThemeManager.CurrentAccentHex, accentHex, StringComparison.OrdinalIgnoreCase))
        {
            StudioThemeManager.ApplyTheme(mode, accentHex);
        }

        NavigateToPage(pageIndex);

        Application.DoEvents();
        await Task.Delay(450);
        Application.DoEvents();

        SaveWindowScreenshot(filePath);
    }

    private void SaveWindowScreenshot(string filePath)
    {
        var width = Math.Max(1, Width);
        var height = Math.Max(1, Height);

        using var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var captured = false;

        try
        {
            using var g = Graphics.FromImage(bmp);
            var hdc = g.GetHdc();
            try
            {
                captured = PrintWindow(Handle, hdc, PwRenderFullContent);
            }
            finally
            {
                g.ReleaseHdc(hdc);
            }
        }
        catch
        {
            captured = false;
        }

        if (!captured)
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, width, height));
        }

        bmp.Save(filePath, ImageFormat.Png);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnSystemUserPreferenceChanged;
            _clockTimer.Stop();
            _clockTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
