using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraBars.Docking;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Controls;
using MicBridge.UI.Localization;
using MicBridge.UI.Services;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// Fixed-size archive workspace with global audio controls and a dockable mixer.
/// </summary>
public sealed class MainStudioRibbonForm : BaseStudioForm
{
    private const uint PwRenderFullContent = 0x00000002;
    private const int WmHotkey = 0x0312;
    private const int HotkeyIdToggleOverlay = 0x4D42;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkM = 0x4D;
    private static readonly Size BaseWindowSize = new(1360, 880);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    private static readonly IntPtr HwndTopMost = new(-1);
    private static readonly IntPtr HwndNoTopMost = new(-2);
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoActivate = 0x0010;

    private readonly ISoundboardService _soundboardService;
    private readonly IAudioTrackService _trackService;
    private readonly ICategoryService _categoryService;
    private readonly IVoicePresetService _presetService;
    private readonly IAudioEngineService _audioEngine;
    private readonly IAiAssistantService _aiService;
    private readonly DevExpressNotificationService _notifications;
    private readonly StudioUserPreferences _preferences;
    private readonly bool _isSmokeCapture;

    // Core DevExpress containers
    private readonly StatusStrip _statusBar;
    private readonly SimpleButton _editSlot;
    private readonly SimpleButton _refreshBoard;
    private readonly DockManager _dockManager;
    private readonly DockPanel _mixerDockPanel;
    private readonly Panel _workspaceContainer;
    private readonly NavigationFrame _navFrame;
    private readonly SplitContainerControl _archiveSplit;

    // Left 92px Icon Rail
    private readonly PanelControl _leftRailPanel;
    private readonly Panel _railDivider;
    private readonly Panel _brandPanel;
    private readonly PictureBox _logoPictureBox;
    private readonly Image? _brandLogoImage;
    private readonly Panel _railNavStack;
    private readonly SimpleButton _railBtnArchive;
    private readonly SimpleButton _railBtnAi;
    private readonly SimpleButton _railBtnSettings;
    private readonly (SimpleButton Button, string IconKey, int PageIndex)[] _railPageButtons;
    private readonly Panel _railBottomPanel;
    private readonly SimpleButton _railPinBtn;
    private readonly SimpleButton _railThemeBtn;

    // Compact 48px Top Studio Action Bar
    private readonly PanelControl _topActionBar;
    private readonly Panel _topActionDivider;
    private readonly FlowLayoutPanel _topLeftFlow;
    private readonly FlowLayoutPanel _topRightFlow;
    private readonly LabelControl _sectionTitleLabel;
    private readonly LabelControl _topLiveStatusPill;
    private readonly SimpleButton _topBtnMic;
    private readonly SimpleButton _topBtnEffects;
    private readonly SimpleButton _boardEditMode;
    private readonly SimpleButton _topBtnMixer;
    private readonly SimpleButton _topBtnStopAll;

    // Feature modules (3 pages: 0=Arşiv Split, 1=AI Stüdyo, 2=Ayarlar + right AutoHide Live Mixer)
    private readonly SoundboardPanelControl _soundboardControl;
    private readonly LiveMixerPanelControl _mixerControl;
    private readonly LibraryGridControl _libraryControl;
    private readonly AiStudioControl _aiControl;
    private readonly SettingsPanelControl _settingsControl;

    private int _activePageIndex;

    // System tray & global overlay hotkey (Ctrl+Alt+M)
    private readonly Icon? _appIcon;
    private NotifyIcon? _trayIcon;
    private ContextMenuStrip? _trayMenu;
    private ToolStripMenuItem? _trayAlwaysOnTopItem;
    private ToolStripMenuItem? _trayMicItem;
    private bool _overlayAlwaysOnTop;
    private bool _globalHotkeyRegistered;
    private bool _trayBalloonShown;
    private bool _allowClose;

    // Status bar items
    private readonly ToolStripStatusLabel _statusCableItem;
    private readonly ToolStripStatusLabel _statusPresetItem;
    private readonly ToolStripStatusLabel _statusSlotsItem;
    private readonly ToolStripStatusLabel _statusThemeItem;
    private readonly ToolStripStatusLabel _statusHotkeyItem;
    private readonly ToolStripStatusLabel _statusClockItem;
    private readonly System.Windows.Forms.Timer _clockTimer;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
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

        // DPI-safe fixed window size, NO resize grip, double-buffered, native MicBridge icon
        Text = StudioLocalizationManager.T("app.title");
        _appIcon = LoadApplicationIcon();
        if (_appIcon is not null)
        {
            Icon = _appIcon;
        }
        RightToLeft = StudioLocalizationManager.IsRtl
            ? System.Windows.Forms.RightToLeft.Yes
            : System.Windows.Forms.RightToLeft.No;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        SizeGripStyle = SizeGripStyle.Hide;
        var resolvedWindowSize = ComputeFixedWindowSize();
        Size = resolvedWindowSize;
        MinimumSize = resolvedWindowSize;
        MaximumSize = resolvedWindowSize;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        DoubleBuffered = true;

        _statusBar = new StatusStrip { SizingGrip = false, ShowItemToolTips = true };

        // Status items
        _statusCableItem = CreateStatusItem("Sanal Kablo: Hazırlanıyor");
        _statusPresetItem = CreateStatusItem("Profil: —");
        _statusSlotsItem = CreateStatusItem("Slotlar: 0 / 12");
        _statusThemeItem = CreateStatusItem("Tema: Obsidian Koyu");
        _statusHotkeyItem = CreateStatusItem("Overlay: Ctrl+Alt+M");
        _statusClockItem = CreateStatusItem(DateTime.Now.ToString("HH:mm:ss"));
        _statusCableItem.Spring = true;
        _statusCableItem.TextAlign = ContentAlignment.MiddleLeft;
        _statusBar.Items.AddRange(new ToolStripItem[]
        {
            _statusCableItem, _statusPresetItem, _statusSlotsItem,
            _statusThemeItem, _statusHotkeyItem, _statusClockItem
        });


        // 3. Instantiate feature modules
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
            _notifications,
            applyLanguage: ApplyAndPersistLanguage);

        // 4. Left Narrow Icon Rail (92px wide)
        _leftRailPanel = new PanelControl
        {
            Dock = DockStyle.Left,
            Width = 92,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0)
        };

        _railDivider = new Panel
        {
            Dock = DockStyle.Right,
            Width = 1
        };

        _brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(0)
        };

        _brandLogoImage = LoadBrandLogoImage();
        _logoPictureBox = new PictureBox
        {
            Size = new Size(48, 48),
            Location = new Point(22, 8),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Image = _brandLogoImage
        };
        _brandPanel.Controls.Add(_logoPictureBox);

        _railNavStack = new Panel
        {
            Dock = DockStyle.Top,
            Height = 312,
            Padding = new Padding(8, 6, 9, 4)
        };

        _railBtnArchive = CreateRailNavButton(GetSectionTitle(0), "soundboard");
        _railBtnArchive.Click += (_, _) => NavigateToPage(0);

        _railBtnAi = CreateRailNavButton(GetSectionTitle(1), "ai");
        _railBtnAi.Click += (_, _) => NavigateToPage(1);

        _railBtnSettings = CreateRailNavButton(GetSectionTitle(2), "settings");
        _railBtnSettings.Click += (_, _) => NavigateToPage(2);

        _railPageButtons = new[]
        {
            (_railBtnArchive, "soundboard", 0),
            (_railBtnAi, "ai", 1),
            (_railBtnSettings, "settings", 2)
        };

        // Add in reverse order for DockStyle.Top stacking with clean 6px vertical gaps
        var railButtonsOrdered = new[] { _railBtnArchive, _railBtnAi, _railBtnSettings };
        for (var i = railButtonsOrdered.Length - 1; i >= 0; i--)
        {
            var btn = railButtonsOrdered[i];
            btn.Dock = DockStyle.Top;
            if (i < railButtonsOrdered.Length - 1)
            {
                _railNavStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent });
            }
            _railNavStack.Controls.Add(btn);
        }

        _railBottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 96,
            Padding = new Padding(8, 4, 9, 10)
        };

        _railPinBtn = CreateRailUtilityButton("Üstte Tut", "pin");
        _railPinBtn.ToolTip = "Pencereyi diğer uygulamaların üzerinde sabitler (Kısayol: Ctrl+Alt+M)";
        _railPinBtn.Dock = DockStyle.Top;
        _railPinBtn.Click += (_, _) => SetOverlayAlwaysOnTop(!_overlayAlwaysOnTop);

        _railThemeBtn = CreateRailUtilityButton("Tema", "sun");
        _railThemeBtn.ToolTip = "Koyu / Yumuşak Krem temaları arasında geçiş yap";
        _railThemeBtn.Dock = DockStyle.Bottom;
        _railThemeBtn.Click += (_, _) => ToggleThemeMode();

        _railBottomPanel.Controls.Add(_railThemeBtn);
        _railBottomPanel.Controls.Add(_railPinBtn);

        _leftRailPanel.Controls.Add(_railNavStack);
        _leftRailPanel.Controls.Add(_brandPanel);
        _leftRailPanel.Controls.Add(_railBottomPanel);
        _leftRailPanel.Controls.Add(_railDivider);

        // 5. Compact 48px Top Studio Action Bar inside _workspaceContainer
        _topActionBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 48,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 7, 14, 7)
        };

        _topActionDivider = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1
        };

        _topLeftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        _sectionTitleLabel = new LabelControl
        {
            Text = GetSectionTitle(0),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 5, 14, 0)
        };
        _sectionTitleLabel.Appearance.Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold);
        _sectionTitleLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _sectionTitleLabel.Appearance.Options.UseFont = true;
        _sectionTitleLabel.Appearance.Options.UseTextOptions = true;

        _topLiveStatusPill = new LabelControl
        {
            Text = $"● {StudioLocalizationManager.T("nav.mic_on_short")}  ·  {StudioLocalizationManager.T("nav.dsp_active_short")}",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(11, 5, 11, 5),
            Margin = new Padding(0, 3, 0, 0)
        };
        _topLiveStatusPill.Appearance.Font = new Font("Consolas", 8f, FontStyle.Bold);
        _topLiveStatusPill.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _topLiveStatusPill.Appearance.Options.UseFont = true;
        _topLiveStatusPill.Appearance.Options.UseTextOptions = true;

        _topLeftFlow.Controls.Add(_sectionTitleLabel);
        _topLeftFlow.Controls.Add(_topLiveStatusPill);

        _topRightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        _topBtnMic = CreateTopActionButton(GetTopMicLabel(), "mic", 104);
        _topBtnMic.Click += (_, _) => _mixerControl.SetMicMuted(!_audioEngine.IsMicMuted, playCueSound: true);

        _topBtnEffects = CreateTopActionButton(GetTopEffectsLabel(), "effects", 96);
        _topBtnEffects.Click += (_, _) =>
        {
            _audioEngine.AreEffectsEnabled = !_audioEngine.AreEffectsEnabled;
            _mixerControl.SyncFromEngine();
            StyleTopActionBar();
            UpdateStatusBarAndPills();
        };

        _boardEditMode = CreateTopActionButton(GetTopEditModeLabel(), "edit", 136);
        _boardEditMode.Click += (_, _) => SetSoundboardEditMode(!_soundboardControl.IsEditMode);

        _topBtnMixer = CreateTopActionButton(GetTopMixerLabel(), "mixer", 88);
        _topBtnMixer.Click += (_, _) => ToggleMixerDockVisibility();

        _topBtnStopAll = CreateTopActionButton(GetTopStopAllLabel(), "panic", 122);
        _topBtnStopAll.Click += async (_, _) => await _soundboardControl.StopAllAsync();

        _topRightFlow.Controls.AddRange(new Control[]
        {
            _topBtnMic,
            _topBtnEffects,
            _topBtnMixer,
            _topBtnStopAll
        });

        _topActionBar.Controls.Add(_topLeftFlow);
        _topActionBar.Controls.Add(_topRightFlow);

        // 6. Page 0 — Arşiv Split Workspace (2x6 Soundboard | Full Library side-by-side)
        _archiveSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = true,
            FixedPanel = SplitFixedPanel.Panel1,
            SplitterPosition = 580,
            ShowSplitGlyph = DefaultBoolean.True,
            BorderStyle = BorderStyles.NoBorder
        };
        _archiveSplit.Panel1.MinSize = 420;
        _archiveSplit.Panel2.MinSize = 420;
        _archiveSplit.Panel2.Padding = new Padding(0);
        _archiveSplit.Panel1.Controls.Add(_soundboardControl);
        _archiveSplit.Panel2.Controls.Add(_libraryControl);

        _editSlot = CreateTopActionButton(StudioLocalizationManager.T("ribbon.btn.edit_slot"), "edit", 110);
        _editSlot.Click += async (_, _) => await _soundboardControl.EditSelectedSlotAsync();
        _refreshBoard = CreateTopActionButton(StudioLocalizationManager.T("ribbon.btn.refresh"), "reset", 80);
        _refreshBoard.Click += async (_, _) => await _soundboardControl.RefreshDataAsync();
        var boardActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 42, WrapContents = false, Padding = new Padding(0, 4, 0, 0)
        };
        boardActions.Controls.AddRange(new Control[] { _boardEditMode, _editSlot, _refreshBoard });
        _archiveSplit.Panel1.Controls.Add(boardActions);
        boardActions.SizeChanged += (_, _) => StudioThemeManager.FitActions(boardActions, _boardEditMode, _editSlot, _refreshBoard);
        _topActionBar.SizeChanged += (_, _) => FitGlobalActions();

        // 7. Instant-switch NavigationFrame hosting 3 studio pages (0=Arşiv, 1=AI Stüdyo, 2=Ayarlar)
        _navFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False
        };
        AddNavigationPage(_archiveSplit, "pageArchive");
        AddNavigationPage(_aiControl, "pageAi");
        AddNavigationPage(_settingsControl, "pageSettings");

        // Center content wrapper
        _workspaceContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0)
        };
        _workspaceContainer.Controls.Add(_navFrame);
        _workspaceContainer.Controls.Add(_topActionDivider);
        _workspaceContainer.Controls.Add(_topActionBar);

        // 8. DockManager with right LiveMixer DockPanel (starts in AutoHide so Arşiv split is wide & breathable)
        _dockManager = new DockManager(this);

        _mixerDockPanel = _dockManager.AddPanel(DockingStyle.Right);
        _mixerDockPanel.Text = StudioLocalizationManager.T("dock.live_mixer");
        _mixerDockPanel.Width = 336;
        _mixerDockPanel.Options.ShowCloseButton = true;
        _mixerDockPanel.Options.AllowFloating = false;
        _mixerDockPanel.ControlContainer.Controls.Add(_mixerControl);
        _mixerDockPanel.Visibility = DockVisibility.AutoHide;

        _dockManager.VisibilityChanged += (_, _) => StyleTopActionBar();

        // Add primary containers to form in correct WinForms Z-order
        Controls.Add(_workspaceContainer);
        Controls.Add(_leftRailPanel);
        Controls.Add(_statusBar);

        // 9. Wire cross-module events
        _soundboardControl.SoundboardChanged += (_, _) => UpdateStatusBarAndPills();

        _mixerControl.MixerStateChanged += (_, _) =>
        {
            StyleTopActionBar();
            UpdateStatusBarAndPills();
        };

        _libraryControl.LibraryChanged += async (_, _) =>
        {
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

        _aiControl.TrackGenerated += async (_, _) =>
        {
            await _libraryControl.RefreshDataAsync();
            await _soundboardControl.RefreshDataAsync();
            await _mixerControl.RefreshMicCueTracksAsync();
            UpdateStatusBarAndPills();
        };

        _aiControl.TrackAssignRequested += async (_, track) =>
        {
            NavigateToPage(0);
            await _soundboardControl.AssignTrackToSlotWithDialogAsync(track);
            UpdateStatusBarAndPills();
        };

        // 10. Clock timer, System Tray icon & Windows system theme change listener
        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _clockTimer.Tick += (_, _) => _statusClockItem.Text = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Start();

        if (!_isSmokeCapture)
        {
            InitializeSystemTray();
        }

        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemUserPreferenceChanged;
        Shown += OnFormShown;
    }

    private static Size ComputeFixedWindowSize()
    {
        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040);
        var width = Math.Min(BaseWindowSize.Width, Math.Max(1120, workArea.Width - 20));
        var height = Math.Min(BaseWindowSize.Height, Math.Max(720, workArea.Height - 20));
        return new Size(width, height);
    }

    private static Icon? LoadApplicationIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "micbridge.ico");
            if (File.Exists(iconPath))
            {
                return new Icon(iconPath);
            }

            return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            return null;
        }
    }

    private static Image? LoadBrandLogoImage()
    {
        try
        {
            var logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "micbridge-logo.png");
            if (!File.Exists(logoPath))
            {
                return null;
            }

            using var stream = new FileStream(logoPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var img = Image.FromStream(stream);
            return new Bitmap(img);
        }
        catch
        {
            return null;
        }
    }

    private static SimpleButton CreateRailNavButton(string caption, string iconKey)
    {
        var btn = new SimpleButton
        {
            Text = StudioLocalizationManager.EscapeMnemonic(caption),
            Height = 72,
            Tag = iconKey,
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.TopCenter,
                ImageToTextIndent = 5,
                SvgImageSize = new Size(22, 22)
            }
        };
        btn.Appearance.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        btn.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        btn.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        btn.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;
        btn.Appearance.Options.UseFont = true;
        btn.Appearance.Options.UseTextOptions = true;
        return btn;
    }

    private static SimpleButton CreateRailUtilityButton(string caption, string iconKey)
    {
        var btn = new SimpleButton
        {
            Text = StudioLocalizationManager.EscapeMnemonic(caption),
            Height = 36,
            Tag = iconKey,
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 5,
                SvgImageSize = new Size(14, 14)
            }
        };
        btn.Appearance.Font = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold);
        btn.Appearance.Options.UseFont = true;
        return btn;
    }

    private static SimpleButton CreateTopActionButton(string caption, string iconKey, int minWidth)
    {
        var font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        var btn = new SimpleButton
        {
            Text = StudioLocalizationManager.EscapeMnemonic(caption),
            ToolTip = caption,
            AccessibleName = caption,
            Height = 32,
            Width = Math.Max(minWidth, TextRenderer.MeasureText(caption, font).Width + 42),
            Margin = new Padding(6, 1, 0, 0),
            Tag = iconKey,
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 6,
                SvgImageSize = new Size(15, 15)
            }
        };
        btn.Appearance.Font = font;
        btn.Appearance.Options.UseFont = true;
        return btn;
    }

    private static string GetSectionTitle(int pageIndex)
    {
        var isTr = StudioLocalizationManager.CurrentCode == "tr";
        return pageIndex switch
        {
            0 => isTr ? "Arşiv" : StudioLocalizationManager.T("nav.soundboard"),
            1 => isTr ? "AI Stüdyo" : StudioLocalizationManager.T("nav.ai"),
            2 => isTr ? "Ayarlar" : StudioLocalizationManager.T("nav.settings"),
            _ => isTr ? "Arşiv" : StudioLocalizationManager.T("nav.soundboard")
        };
    }

    private static string GetTopMicLabel() =>
        StudioLocalizationManager.CurrentCode == "tr"
            ? "Mikrofon"
            : StudioLocalizationManager.T("ribbon.btn.mic_on");

    private static string GetTopEffectsLabel() =>
        StudioLocalizationManager.CurrentCode == "tr"
            ? "Efektler"
            : StudioLocalizationManager.T("ribbon.btn.effects_on");

    private static string GetTopEditModeLabel() =>
        StudioLocalizationManager.CurrentCode == "tr"
            ? "Düzenleme Modu"
            : StudioLocalizationManager.T("ribbon.btn.pad_view");

    private static string GetTopMixerLabel() =>
        StudioLocalizationManager.CurrentCode == "tr"
            ? "Mikser"
            : StudioLocalizationManager.T("dock.live_mixer");

    private static string GetTopStopAllLabel() =>
        StudioLocalizationManager.CurrentCode == "tr"
            ? "Tümünü Durdur (ESC)"
            : StudioLocalizationManager.T("ribbon.btn.panic_stop");

    private void SetSoundboardEditMode(bool enabled)
    {
        if (enabled && _activePageIndex != 0)
        {
            NavigateToPage(0);
        }

        _soundboardControl.SetEditMode(enabled);
        StyleTopActionBar();
    }

    private void ToggleMixerDockVisibility()
    {
        _mixerDockPanel.Visibility = _mixerDockPanel.Visibility == DockVisibility.Visible
            ? DockVisibility.AutoHide
            : DockVisibility.Visible;
    }

    private void InitializeSystemTray()
    {
        _trayMenu = new ContextMenuStrip();

        var toggleItem = new ToolStripMenuItem("Göster / Gizle  (Ctrl+Alt+M)");
        toggleItem.Font = new Font(toggleItem.Font, FontStyle.Bold);
        toggleItem.Click += (_, _) => ToggleOverlayFromAnyApp();

        _trayAlwaysOnTopItem = new ToolStripMenuItem("Her Zaman Üstte (Overlay)")
        {
            CheckOnClick = false,
            Checked = _overlayAlwaysOnTop
        };
        _trayAlwaysOnTopItem.Click += (_, _) => SetOverlayAlwaysOnTop(!_overlayAlwaysOnTop);

        _trayMicItem = new ToolStripMenuItem("Mikrofon Aç / Kapa");
        _trayMicItem.Click += (_, _) => _mixerControl.SetMicMuted(!_audioEngine.IsMicMuted, playCueSound: true);

        var stopAllItem = new ToolStripMenuItem("Tüm Sesleri Durdur");
        stopAllItem.Click += async (_, _) => await _soundboardControl.StopAllAsync();

        var exitItem = new ToolStripMenuItem("Çıkış");
        exitItem.Click += (_, _) =>
        {
            _allowClose = true;
            Close();
        };

        _trayMenu.Items.Add(toggleItem);
        _trayMenu.Items.Add(_trayAlwaysOnTopItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(_trayMicItem);
        _trayMenu.Items.Add(stopAllItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = _appIcon ?? SystemIcons.Application,
            Text = "MicBridge Studio (Ctrl+Alt+M)",
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleOverlayFromAnyApp();
            }
        };
        _trayIcon.DoubleClick += (_, _) => ShowAsOverlay();
    }

    private void SetOverlayAlwaysOnTop(bool enabled)
    {
        _overlayAlwaysOnTop = enabled;
        TopMost = enabled;
        if (IsHandleCreated)
        {
            SetWindowPos(
                Handle,
                enabled ? HwndTopMost : HwndNoTopMost,
                0,
                0,
                0,
                0,
                SwpNoMove | SwpNoSize | SwpNoActivate);
        }
        if (_trayAlwaysOnTopItem is not null)
        {
            _trayAlwaysOnTopItem.Checked = enabled;
        }
        StyleLeftRail();
    }

    private void ToggleOverlayFromAnyApp()
    {
        if (Visible && WindowState != FormWindowState.Minimized && GetForegroundWindow() == Handle)
        {
            HideToTray(showBalloonOnce: false);
        }
        else
        {
            ShowAsOverlay();
        }
    }

    private void ShowAsOverlay()
    {
        if (!Visible)
        {
            Show();
        }

        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        // Temporarily elevate TopMost so Windows reliably raises the window above active apps/games
        var keepTopMost = _overlayAlwaysOnTop;
        TopMost = true;
        BringToFront();
        Activate();
        SetForegroundWindow(Handle);
        if (!keepTopMost)
        {
            TopMost = false;
        }
    }

    private void HideToTray(bool showBalloonOnce)
    {
        Hide();
        if (showBalloonOnce && !_trayBalloonShown && _trayIcon is not null)
        {
            _trayBalloonShown = true;
            _trayIcon.ShowBalloonTip(
                2200,
                "MicBridge Studio",
                "Sistem tepsisinde çalışıyor. Ctrl+Alt+M ile istediğiniz uygulamanın üzerinde açabilirsiniz.",
                ToolTipIcon.Info);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_isSmokeCapture && !_globalHotkeyRegistered)
        {
            _globalHotkeyRegistered = RegisterHotKey(
                Handle,
                HotkeyIdToggleOverlay,
                ModControl | ModAlt | ModNoRepeat,
                VkM);
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_globalHotkeyRegistered)
        {
            UnregisterHotKey(Handle, HotkeyIdToggleOverlay);
            _globalHotkeyRegistered = false;
        }
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyIdToggleOverlay)
        {
            ToggleOverlayFromAnyApp();
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose && !_isSmokeCapture && _trayIcon is not null && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray(showBalloonOnce: true);
            return;
        }

        base.OnFormClosing(e);
    }

    private static ToolStripStatusLabel CreateStatusItem(string text) =>
        new(text) { AutoToolTip = true, Padding = new Padding(6, 0, 6, 0) };

    private void AddNavigationPage(Control content, string name)
    {
        var page = new NavigationPage { Name = name };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        _navFrame.Pages.Add(page);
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

        _activePageIndex = 0;
        _navFrame.SelectedPageIndex = 0;
        _sectionTitleLabel.Text = GetSectionTitle(0);
        StyleLeftRail();
        StyleTopActionBar();
        UpdateStatusBarAndPills();
    }

    /// <summary>
    /// Instant zero-lag page switch across the 3 Arşiv workspace pages (0=Arşiv, 1=AI Stüdyo, 2=Ayarlar).
    /// </summary>
    public void NavigateToPage(int index)
    {
        if (index < 0 || index >= _navFrame.Pages.Count || index == _activePageIndex)
        {
            return;
        }

        _activePageIndex = index;

        _leftRailPanel.SuspendLayout();
        try
        {
            _navFrame.SelectedPageIndex = index;
            _sectionTitleLabel.Text = GetSectionTitle(index);
            FitGlobalActions();
            StyleLeftRail();
        }
        finally
        {
            _leftRailPanel.ResumeLayout(false);
        }
    }

    private void ApplyAndPersistLanguage(string languageCode)
    {
        StudioLocalizationManager.ApplyLanguage(languageCode);

        if (!_isSmokeCapture)
        {
            _preferences.LanguageCode = StudioLocalizationManager.CurrentCode;
            StudioUserPreferences.Save(_preferences);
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

    public override void ApplyLanguage()
    {
        SuspendLayout();
        try
        {
            var targetRtl = StudioLocalizationManager.IsRtl
                ? System.Windows.Forms.RightToLeft.Yes
                : System.Windows.Forms.RightToLeft.No;
            if (RightToLeft != targetRtl)
            {
                RightToLeft = targetRtl;
            }

            Text = StudioLocalizationManager.T("app.title");

            _railBtnArchive.Text = StudioLocalizationManager.EscapeMnemonic(GetSectionTitle(0));
            _railBtnAi.Text = StudioLocalizationManager.EscapeMnemonic(GetSectionTitle(1));
            _railBtnSettings.Text = StudioLocalizationManager.EscapeMnemonic(GetSectionTitle(2));

            _sectionTitleLabel.Text = GetSectionTitle(_activePageIndex);

            UpdateTopButtonCaption(_topBtnMic, GetTopMicLabel(), 96);
            UpdateTopButtonCaption(_topBtnEffects, GetTopEffectsLabel(), 92);
            UpdateTopButtonCaption(_boardEditMode, GetTopEditModeLabel(), 126);
            UpdateTopButtonCaption(_editSlot, StudioLocalizationManager.T("ribbon.btn.edit_slot"), 110);
            UpdateTopButtonCaption(_refreshBoard, StudioLocalizationManager.T("ribbon.btn.refresh"), 80);
            StudioThemeManager.FitActions(_editSlot.Parent!, _boardEditMode, _editSlot, _refreshBoard);
            UpdateTopButtonCaption(_topBtnMixer, GetTopMixerLabel(), 86);
            UpdateTopButtonCaption(_topBtnStopAll, GetTopStopAllLabel(), 116);

            _mixerDockPanel.Text = StudioLocalizationManager.T("dock.live_mixer");

            _soundboardControl.ApplyLanguage();
            _mixerControl.ApplyLanguage();
            _libraryControl.ApplyLanguage();
            _aiControl.ApplyLanguage();
            _settingsControl.ApplyLanguage();

            StyleLeftRail();
            StyleTopActionBar();
            UpdateStatusBarAndPills();
        }
        finally
        {
            ResumeLayout(true);
            Invalidate(true);
        }
    }

    private void FitGlobalActions()
    {
        StudioThemeManager.FitActions(_topActionBar, _topBtnMic, _topBtnEffects, _topBtnMixer, _topBtnStopAll);
        _topLiveStatusPill.Visible = _topLeftFlow.Width >=
            _sectionTitleLabel.PreferredSize.Width + _topLiveStatusPill.PreferredSize.Width + 36;
    }

    private static void UpdateTopButtonCaption(SimpleButton btn, string rawCaption, int minWidth)
    {
        btn.ToolTip = btn.AccessibleName = rawCaption;
        btn.Text = StudioLocalizationManager.EscapeMnemonic(rawCaption);
        btn.Width = Math.Max(minWidth, TextRenderer.MeasureText(rawCaption, btn.Appearance.Font).Width + 42);
    }

    public override void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        SuspendLayout();
        try
        {
            base.ApplyTheme(_palette);

            StudioThemeManager.StyleChrome(_statusBar, _dockManager, _palette);

            _workspaceContainer.BackColor = _palette.Background;

            _leftRailPanel.Appearance.BackColor = _palette.Surface;
            _leftRailPanel.Appearance.Options.UseBackColor = true;
            _railDivider.BackColor = _palette.Border;
            _brandPanel.BackColor = _palette.Surface;
            _railNavStack.BackColor = _palette.Surface;
            _railBottomPanel.BackColor = _palette.Surface;

            _topActionBar.Appearance.BackColor = _palette.Surface;
            _topActionBar.Appearance.Options.UseBackColor = true;
            _topActionDivider.BackColor = _palette.Border;
            _topLeftFlow.BackColor = _palette.Surface;
            _topRightFlow.BackColor = _palette.Surface;
            _sectionTitleLabel.Appearance.ForeColor = _palette.Text;
            _sectionTitleLabel.Appearance.Options.UseForeColor = true;

            _archiveSplit.BackColor = _palette.Border;
            _archiveSplit.Panel1.BackColor = _palette.Background;
            _archiveSplit.Panel2.BackColor = _palette.Background;

            _navFrame.Appearance.BackColor = _palette.Background;
            _navFrame.Appearance.Options.UseBackColor = true;

            _soundboardControl.ApplyTheme(_palette);
            _mixerControl.ApplyTheme(_palette);
            _libraryControl.ApplyTheme(_palette);
            _aiControl.ApplyTheme(_palette);
            _settingsControl.ApplyTheme(_palette);

            StyleLeftRail();
            StyleTopActionBar();
            UpdateStatusBarAndPills();
        }
        finally
        {
            ResumeLayout(true);
            Invalidate(true);
        }
    }

    private void StyleLeftRail()
    {
        foreach (var (btn, iconKey, pageIdx) in _railPageButtons)
        {
            var isActive = pageIdx == _activePageIndex;
            StudioThemeManager.StyleButton(
                btn,
                _palette,
                isPrimary: isActive,
                cornerRadiusLogicalPx: StudioShapeTokens.ProminentButtonCornerRadiusPx);
            var iconColor = isActive
                ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent)
                : _palette.Secondary;
            btn.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, iconColor);
        }

        StudioThemeManager.StyleButton(_railPinBtn, _palette, isPrimary: _overlayAlwaysOnTop);
        _railPinBtn.Text = StudioLocalizationManager.CurrentCode == "tr"
            ? (_overlayAlwaysOnTop ? "Üstte" : "Üstte Tut")
            : (_overlayAlwaysOnTop ? "Pinned" : "Pin Top");
        var pinColor = _overlayAlwaysOnTop
            ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent)
            : _palette.Secondary;
        _railPinBtn.ImageOptions.SvgImage = StudioSvgIcons.Get("pin", pinColor);

        var isDark = StudioThemeManager.ResolvedMode == StudioThemeMode.Dark;
        StudioThemeManager.StyleButton(_railThemeBtn, _palette);
        _railThemeBtn.Text = StudioLocalizationManager.CurrentCode == "tr" ? "Tema" : (isDark ? "Light" : "Dark");
        _railThemeBtn.ImageOptions.SvgImage = StudioSvgIcons.Get(isDark ? "sun" : "moon", _palette.Accent);
    }

    private void StyleTopActionBar()
    {
        var micOn = !_audioEngine.IsMicMuted;
        StudioThemeManager.StyleButton(_topBtnMic, _palette, isPrimary: micOn);
        _topBtnMic.ImageOptions.SvgImage = StudioSvgIcons.Get(
            micOn ? "mic" : "mic_off",
            micOn ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent) : _palette.Amber);

        var fxOn = _audioEngine.AreEffectsEnabled;
        StudioThemeManager.StyleButton(_topBtnEffects, _palette, isPrimary: fxOn);
        _topBtnEffects.ImageOptions.SvgImage = StudioSvgIcons.Get(
            "effects",
            fxOn ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent) : _palette.Muted);

        StudioThemeManager.StyleButton(_editSlot, _palette);
        StudioThemeManager.StyleButton(_refreshBoard, _palette);
        _editSlot.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Secondary);
        _refreshBoard.ImageOptions.SvgImage = StudioSvgIcons.Get("reset", _palette.Secondary);
        var editOn = _soundboardControl.IsEditMode;
        StudioThemeManager.StyleButton(_boardEditMode, _palette, isPrimary: editOn);
        _boardEditMode.ImageOptions.SvgImage = StudioSvgIcons.Get(
            "edit",
            editOn ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent) : _palette.Secondary);

        var mixerOpen = _mixerDockPanel.Visibility == DockVisibility.Visible;
        StudioThemeManager.StyleButton(_topBtnMixer, _palette, isPrimary: mixerOpen);
        _topBtnMixer.ImageOptions.SvgImage = StudioSvgIcons.Get(
            "mixer",
            mixerOpen ? StudioPaletteTokens.GetOnAccentColor(_palette.Accent) : _palette.Secondary);

        StudioThemeManager.StyleButton(_topBtnStopAll, _palette, isDanger: true);
        _topBtnStopAll.ImageOptions.SvgImage = StudioSvgIcons.Get("panic", Color.White);
    }

    private void UpdateStatusBarAndPills()
    {
        var defaultText = StudioLocalizationManager.T("common.default");
        var cableText = _audioEngine.IsVirtualCableActive
            ? StudioLocalizationManager.FormatM("status.virtual_cable", _audioEngine.SelectedOutputDevice?.Name ?? defaultText)
            : StudioLocalizationManager.FormatM("status.output", _audioEngine.SelectedOutputDevice?.Name ?? defaultText);

        _statusCableItem.Text = cableText;
        _statusPresetItem.Text = StudioLocalizationManager.FormatM(
            "status.profile",
            _audioEngine.ActivePreset?.PresetName ?? StudioLocalizationManager.T("status.default_profile"));
        _statusSlotsItem.Text = StudioLocalizationManager.FormatM("status.slots", _soundboardControl.AssignedSlotCount);

        var darkName = StudioLocalizationManager.T("theme.dark");
        var creamName = StudioLocalizationManager.T("theme.cream");
        var themeCaption = StudioThemeManager.CurrentMode switch
        {
            StudioThemeMode.System => StudioLocalizationManager.Format(
                "theme.system_resolved",
                StudioThemeManager.ResolvedMode == StudioThemeMode.Dark ? darkName : creamName),
            StudioThemeMode.WarmCream => creamName,
            _ => darkName
        };
        var matchedPreset = StudioPaletteTokens.PresetFor(StudioThemeManager.CurrentAccentHex);
        var accentLabel = matchedPreset is not null
            ? StudioLocalizationManager.AccentName(matchedPreset)
            : StudioThemeManager.CurrentAccentHex;
        _statusThemeItem.Text = StudioLocalizationManager.FormatM("status.theme", themeCaption, accentLabel);

        var micLabel = _audioEngine.IsMicMuted
            ? StudioLocalizationManager.T("nav.mic_muted_short")
            : StudioLocalizationManager.T("nav.mic_on_short");
        var fxLabel = _audioEngine.AreEffectsEnabled
            ? StudioLocalizationManager.T("nav.dsp_active_short")
            : StudioLocalizationManager.T("nav.dsp_bypass_short");
        _topLiveStatusPill.Text = $"● {micLabel}  ·  {fxLabel}";

        FitGlobalActions();
        var pillFg = _audioEngine.IsMicMuted ? _palette.Amber : _palette.Accent;
        var pillBg = _audioEngine.IsMicMuted
            ? StudioPaletteTokens.Blend(_palette.Amber, _palette.Surface2, 0.20)
            : _palette.AccentSurfaceTint(0.18);
        var pillBorder = StudioPaletteTokens.Blend(pillFg, _palette.Border, 0.35);
        StudioThemeManager.StylePillLabel(
            _topLiveStatusPill,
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
    /// Captures full-window studio screenshots across the 3 Arşiv pages (0=Arşiv, 1=AI Stüdyo, 2=Ayarlar),
    /// both themes, and preset accents for visual QA.
    /// </summary>
    public async Task RunSmokeCaptureAsync(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        _notifications.SuppressNotifications = true;

        Size = ComputeFixedWindowSize();
        CenterToScreen();
        Activate();

        await CaptureViewAsync(0, StudioThemeMode.Dark, "#10B981", Path.Combine(outputDir, "01_dark_archive.png"));
        await CaptureViewAsync(0, StudioThemeMode.WarmCream, "#10B981", Path.Combine(outputDir, "02_cream_archive.png"));
        await CaptureViewAsync(0, StudioThemeMode.WarmCream, "#2563EB", Path.Combine(outputDir, "03_cream_archive_blue.png"));
        await CaptureViewAsync(1, StudioThemeMode.Dark, "#10B981", Path.Combine(outputDir, "04_dark_ai.png"));
        await CaptureViewAsync(1, StudioThemeMode.WarmCream, "#10B981", Path.Combine(outputDir, "05_cream_ai.png"));
        await CaptureViewAsync(2, StudioThemeMode.Dark, "#10B981", Path.Combine(outputDir, "06_dark_settings.png"));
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
            if (_trayIcon is not null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayMenu?.Dispose();
            _trayMenu = null;
            _brandLogoImage?.Dispose();
            _appIcon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
