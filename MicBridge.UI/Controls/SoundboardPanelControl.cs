using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Tile;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Dialogs;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// 2x6 horizontal card 12-pad soundboard built on DevExpress GridControl + TileView
/// using native HTML &amp; CSS templates, live 11-bar animated playing waveform,
/// right-click PopupMenu, Drag &amp; Drop assignment, and smooth playback progress.
/// </summary>
public sealed class SoundboardPanelControl : XtraUserControl, IStudioThemeAware, IStudioLanguageAware
{
    private const int GridColumns = 2;
    private const int GridRows = 6;
    private const int TileGap = 8;
    private const int OuterPadding = 8;

    private readonly ISoundboardService _soundboardService;
    private readonly IAudioTrackService _trackService;
    private readonly ICategoryService _categoryService;
    private readonly IAudioEngineService _audioEngine;
    private readonly INotificationService _notifications;

    private readonly BindingList<SoundboardPadViewModel> _pads = new();
    private readonly Dictionary<int, SoundboardPadViewModel> _padBySlot = new();
    private IReadOnlyList<Category> _categories = Array.Empty<Category>();
    private int? _selectedCategoryFilterId;
    private int? _selectedSlotNumber;
    private int? _focusedSlotNumber;
    private int? _dragHoverSlotNumber;
    private bool _isEditMode;
    private readonly Dictionary<string, DevExpress.Utils.Html.HtmlTemplate> _htmlTemplateCache = new(StringComparer.Ordinal);
    private StudioPalette _palette = StudioThemeManager.CurrentPalette;

    // 90ms live waveform + progress animation timer (runs ONLY while >= 1 pad is playing)
    private readonly System.Windows.Forms.Timer _waveTimer;
    private int _waveTick;

    // Header UI (single-row 42px category filter strip + optional Edit Mode pill)
    private readonly PanelControl _headerPanel;
    private readonly LabelControl _editModePill;
    private readonly FlowLayoutPanel _filterFlow;
    private readonly List<SimpleButton> _filterButtons = new();

    // Main TileView grid
    private readonly GridControl _gridControl;
    private readonly TileView _tileView;

    // Context menu
    private readonly BarManager _barManager;
    private readonly PopupMenu _slotPopupMenu;
    private readonly BarButtonItem _menuAssignItem;
    private readonly BarButtonItem _menuPlayStopItem;
    private readonly BarButtonItem _menuToggleDuckingItem;
    private readonly BarButtonItem _menuToggleLoopItem;
    private readonly BarButtonItem _menuClearSlotItem;
    private SoundboardPadViewModel? _contextPad;

    public int AssignedSlotCount => _pads.Count(p => p.IsAssigned);
    public bool IsEditMode => _isEditMode;

    public void SetEditMode(bool enabled)
    {
        if (_isEditMode == enabled)
        {
            return;
        }

        _isEditMode = enabled;
        UpdateEditModeVisuals();
    }

    private void UpdateEditModeVisuals()
    {
        _editModePill.Visible = _isEditMode;
        if (_isEditMode)
        {
            _editModePill.Text = StudioLocalizationManager.CurrentCode == "tr"
                ? "DÜZENLEME MODU"
                : StudioLocalizationManager.T("ribbon.btn.pad_view").ToUpperInvariant();
            StudioThemeManager.StylePillLabel(
                _editModePill,
                StudioPaletteTokens.Blend(_palette.Amber, _palette.Surface2, 0.24),
                _palette.Amber,
                StudioPaletteTokens.Blend(_palette.Amber, _palette.Border, 0.45),
                StudioShapeTokens.PillCornerRadiusPx);
        }
    }

    public event EventHandler? SoundboardChanged;

    public SoundboardPanelControl(
        ISoundboardService soundboardService,
        IAudioTrackService trackService,
        ICategoryService categoryService,
        IAudioEngineService audioEngine,
        INotificationService notifications)
    {
        _soundboardService = soundboardService ?? throw new ArgumentNullException(nameof(soundboardService));
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        Dock = DockStyle.Fill;
        Padding = new Padding(0);

        // 1. Sleek single-row 42px category filter strip
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 42,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(OuterPadding, 6, OuterPadding, 4)
        };

        _editModePill = new LabelControl
        {
            Dock = DockStyle.Right,
            Text = "DÜZENLEME MODU",
            Visible = false,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(10, 5, 10, 5),
            Margin = new Padding(6, 0, 0, 0)
        };
        _editModePill.Appearance.Font = new Font("Consolas", 8f, FontStyle.Bold);
        _editModePill.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _editModePill.Appearance.Options.UseFont = true;
        _editModePill.Appearance.Options.UseTextOptions = true;

        _filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 1, 0, 0),
            Margin = new Padding(0),
            AutoScroll = false
        };

        _headerPanel.Controls.Add(_filterFlow);
        _headerPanel.Controls.Add(_editModePill);

        // 2. GridControl + TileView with HTML & CSS Template
        _gridControl = new GridControl
        {
            Dock = DockStyle.Fill,
            AllowDrop = true
        };

        _tileView = new TileView(_gridControl);
        _gridControl.MainView = _tileView;
        _gridControl.ViewCollection.Add(_tileView);

        ConfigureTileView();

        _gridControl.DataSource = _pads;
        _gridControl.Resize += (_, _) => RecalculateTileSize();
        _gridControl.MouseUp += OnGridMouseUp;
        _gridControl.Enter += (_, _) => UpdateFocusedSlotFromGrid();
        _gridControl.Leave += (_, _) => SetFocusedSlot(null);
        _gridControl.ChangeUICues += (_, e) =>
        {
            if (e.ChangeFocus)
            {
                UpdateFocusedSlotFromGrid();
            }
        };
        _gridControl.KeyDown += OnGridKeyDown;
        _gridControl.DragEnter += OnGridDragEnter;
        _gridControl.DragOver += OnGridDragOver;
        _gridControl.DragLeave += OnGridDragLeave;
        _gridControl.DragDrop += OnGridDragDrop;

        // 3. 90ms live waveform animation timer (started only when >= 1 pad plays)
        _waveTimer = new System.Windows.Forms.Timer { Interval = 90 };
        _waveTimer.Tick += OnWaveTimerTick;

        // 3. Right-click PopupMenu
        _barManager = new BarManager { Form = this };
        _slotPopupMenu = new PopupMenu(_barManager);

        _menuAssignItem = new BarButtonItem(_barManager, StudioLocalizationManager.TM("soundboard.menu.assign"));
        _menuPlayStopItem = new BarButtonItem(_barManager, StudioLocalizationManager.TM("soundboard.menu.play_stop"));
        _menuToggleDuckingItem = new BarButtonItem(_barManager, StudioLocalizationManager.TM("soundboard.menu.ducking_toggle"));
        _menuToggleLoopItem = new BarButtonItem(_barManager, StudioLocalizationManager.TM("soundboard.menu.loop_toggle"));
        _menuClearSlotItem = new BarButtonItem(_barManager, StudioLocalizationManager.TM("soundboard.menu.clear"));

        _menuAssignItem.ItemClick += async (_, _) =>
        {
            if (_contextPad is not null)
            {
                await OpenSlotAssignDialogAsync(_contextPad.SlotNumber);
            }
        };
        _menuPlayStopItem.ItemClick += async (_, _) =>
        {
            if (_contextPad is not null)
            {
                await TogglePlaySlotAsync(_contextPad.SlotNumber);
            }
        };
        _menuToggleDuckingItem.ItemClick += async (_, _) =>
        {
            if (_contextPad is not null)
            {
                await ToggleSlotFlagAsync(_contextPad.SlotNumber, toggleDucking: true);
            }
        };
        _menuToggleLoopItem.ItemClick += async (_, _) =>
        {
            if (_contextPad is not null)
            {
                await ToggleSlotFlagAsync(_contextPad.SlotNumber, toggleDucking: false);
            }
        };
        _menuClearSlotItem.ItemClick += async (_, _) =>
        {
            if (_contextPad is not null)
            {
                await ClearSlotAsync(_contextPad.SlotNumber);
            }
        };

        _barManager.Items.AddRange(new BarItem[]
        {
            _menuAssignItem,
            _menuPlayStopItem,
            _menuToggleDuckingItem,
            _menuToggleLoopItem,
            _menuClearSlotItem
        });

        _slotPopupMenu.AddItem(_menuAssignItem);
        _slotPopupMenu.AddItem(_menuPlayStopItem);
        _slotPopupMenu.AddItem(_menuToggleDuckingItem).BeginGroup = true;
        _slotPopupMenu.AddItem(_menuToggleLoopItem);
        _slotPopupMenu.AddItem(_menuClearSlotItem).BeginGroup = true;

        Controls.Add(_gridControl);
        Controls.Add(_headerPanel);

        _audioEngine.SlotStateChanged += OnEngineSlotUpdated;
        _audioEngine.SlotProgressChanged += OnEngineSlotUpdated;

        ApplyTheme(_palette);
    }

    private void ConfigureTileView()
    {
        _tileView.OptionsTiles.LayoutMode = TileViewLayoutMode.Default;
        _tileView.OptionsTiles.Orientation = Orientation.Vertical;
        _tileView.OptionsTiles.ColumnCount = GridColumns;
        _tileView.OptionsTiles.IndentBetweenItems = TileGap;
        _tileView.OptionsTiles.Padding = new Padding(OuterPadding, 4, OuterPadding, OuterPadding);
        _tileView.OptionsTiles.ItemPadding = new Padding(0);
        _tileView.OptionsTiles.ItemSize = new Size(240, 88);
        _tileView.OptionsTiles.ScrollMode = TileControlScrollMode.None;
        _tileView.OptionsTiles.HighlightFocusedTileStyle = HighlightFocusedTileStyle.None;
        _tileView.OptionsTiles.ItemBorderVisibility = TileItemBorderVisibility.Never;
        _tileView.OptionsTiles.AllowItemHover = true;
        _tileView.OptionsBehavior.AllowSmoothScrolling = true;
        _tileView.BorderStyle = BorderStyles.NoBorder;
        _tileView.Appearance.ItemNormal.BackColor = Color.Transparent;
        _tileView.Appearance.ItemNormal.Options.UseBackColor = true;

        _tileView.TileHtmlTemplate.Template = BuildTileHtmlTemplate();
        _tileView.CustomItemTemplate += OnCustomItemTemplate;
        _tileView.ItemClick += OnTileItemClick;
        _tileView.FocusedRowChanged += OnTileFocusedRowChanged;
    }

    private bool IsPadBlockedByCategoryFilter(SoundboardPadViewModel pad)
    {
        return _selectedCategoryFilterId.HasValue &&
               (!pad.IsAssigned || pad.CategoryId != _selectedCategoryFilterId.Value);
    }

    private void OnCustomItemTemplate(object? sender, TileViewCustomItemTemplateEventArgs e)
    {
        if (e.RowHandle < 0 || _tileView.GetRow(e.RowHandle) is not SoundboardPadViewModel pad)
        {
            return;
        }

        e.HtmlTemplate = GetOrCreatePadTemplate(pad);
    }

    private DevExpress.Utils.Html.HtmlTemplate GetOrCreatePadTemplate(SoundboardPadViewModel pad)
    {
        // Playing pads animate 11 waveform bars + progress every 90ms; return a fresh lightweight template
        // without caching unbounded animation frames.
        if (pad.IsPlaying)
        {
            return new DevExpress.Utils.Html.HtmlTemplate(
                BuildPadHtmlForState(pad),
                BuildPadCssForState(_palette, pad));
        }

        var key = $"{_palette.Mode}|{_palette.AccentHex}|{pad.StripColorHex}|{pad.StateClass}|{pad.IsAssigned}|{pad.ActionIconClass}";
        if (_htmlTemplateCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var html = BuildPadHtmlForState(pad);
        var css = BuildPadCssForState(_palette, pad);
        var template = new DevExpress.Utils.Html.HtmlTemplate(html, css);
        _htmlTemplateCache[key] = template;
        return template;
    }

    private static string BuildPadHtmlForState(SoundboardPadViewModel pad)
    {
        var topRightHtml = pad.IsPlaying
            ? """
              <div class="wave">
                <div class="wb wb1"></div>
                <div class="wb wb2"></div>
                <div class="wb wb3"></div>
                <div class="wb wb4"></div>
                <div class="wb wb5"></div>
                <div class="wb wb6"></div>
                <div class="wb wb7"></div>
                <div class="wb wb8"></div>
                <div class="wb wb9"></div>
                <div class="wb wb10"></div>
                <div class="wb wb11"></div>
              </div>
              """
            : pad.IsAssigned
                ? """
                  <div class="cat-tag">
                    <div class="cat-dot"></div>
                    <span class="cat-name">${CategoryName}</span>
                  </div>
                  """
                : """<span class="empty-plus">+</span>""";

        return $$"""
            <div class="pad {{pad.StateClass}}">
              <div class="pad-inner">
                <div class="top-row">
                  <span class="hotkey-pill">${KeycapText}</span>
                  {{topRightHtml}}
                </div>
                <div class="bottom-row">
                  <div class="pad-title">${Title}</div>
                  <div class="bottom-right">
                    <span class="duration">${DurationText}</span>
                    <span class="{{pad.ActionIconClass}}">${ActionIconGlyph}</span>
                  </div>
                </div>
              </div>
              <div class="progress-rail">
                <div class="progress-track {{pad.ProgressTrackClass}}">
                  <div class="progress-bar {{pad.ProgressClass}}"></div>
                </div>
              </div>
            </div>
            """;
    }

    private string BuildPadCssForState(StudioPalette p, SoundboardPadViewModel pad)
    {
        var baseCss = BuildTileCssStyles(p);
        var catDotColor = pad.StripColorHex;
        var progWidth = pad.IsPlaying ? Math.Clamp(pad.ProgressPercent, 0, 100) : 0;
        var isDimmed = pad.StateClass.Contains("dimmed", StringComparison.Ordinal);

        if (isDimmed && !pad.IsPlaying)
        {
            var dimBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Surface, p.Background, 0.28));
            var dimBorder = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Border, p.Background, 0.45));
            var dimText = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Muted, p.Background, 0.45));
            return baseCss + $$"""

                .pad,
                .pad:hover,
                .pad:active,
                .pad.focused,
                .pad.dimmed,
                .pad.dimmed:hover,
                .pad.dimmed:active,
                .pad.dimmed.focused {
                  background-color: {{dimBg}};
                  border: 1px solid {{dimBorder}};
                  color: {{dimText}};
                }
                .pad-title,
                .pad.dimmed .pad-title,
                .cat-name,
                .duration,
                .action-play,
                .pad:hover .action-play,
                .empty-plus {
                  color: {{dimText}};
                }
                .hotkey-pill,
                .pad.dimmed .hotkey-pill {
                  color: {{dimText}};
                  background-color: {{dimBg}};
                  border: 1px solid {{dimBorder}};
                }
                .cat-dot {
                  background-color: {{dimBorder}};
                }
                .progress-track,
                .progress-bar {
                  display: none;
                  background-color: transparent;
                }
                """;
        }

        if (!pad.IsPlaying)
        {
            return baseCss + $$"""

                .cat-dot {
                  background-color: {{catDotColor}};
                }
                """;
        }

        return baseCss + $$"""

            .cat-dot {
              background-color: {{catDotColor}};
            }
            .wb1 { height: {{pad.Wave1}}px; }
            .wb2 { height: {{pad.Wave2}}px; }
            .wb3 { height: {{pad.Wave3}}px; }
            .wb4 { height: {{pad.Wave4}}px; }
            .wb5 { height: {{pad.Wave5}}px; }
            .wb6 { height: {{pad.Wave6}}px; }
            .wb7 { height: {{pad.Wave7}}px; }
            .wb8 { height: {{pad.Wave8}}px; }
            .wb9 { height: {{pad.Wave9}}px; }
            .wb10 { height: {{pad.Wave10}}px; }
            .wb11 { height: {{pad.Wave11}}px; }
            .progress-bar.progress-active {
              width: {{progWidth}}%;
              background-color: {{p.AccentHex}};
            }
            """;
    }

    private static string BuildTileHtmlTemplate() => """
        <div class="pad ${StateClass}">
          <div class="pad-inner">
            <div class="top-row">
              <span class="hotkey-pill">${KeycapText}</span>
              <div class="cat-tag">
                <div class="cat-dot"></div>
                <span class="cat-name">${CategoryName}</span>
              </div>
            </div>
            <div class="bottom-row">
              <div class="pad-title">${Title}</div>
              <div class="bottom-right">
                <span class="duration">${DurationText}</span>
                <span class="${ActionIconClass}">${ActionIconGlyph}</span>
              </div>
            </div>
          </div>
          <div class="progress-rail">
            <div class="progress-track ${ProgressTrackClass}">
              <div class="progress-bar ${ProgressClass}"></div>
            </div>
          </div>
        </div>
        """;

    private string BuildTileCssStyles(StudioPalette p)
    {
        var playingBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.24));
        var playingHoverBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.30));
        var playingPressBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.38));
        var playingKeycapBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.28));
        var emptyBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Background, p.Surface, 0.55));
        var hoverBg = StudioPaletteTokens.ToHex(p.Surface2);
        var pressBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.Surface3, 0.14));
        var hoverBorder = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.BorderStrong, 0.25));
        var focusPlayingBorder = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Text, p.Accent, 0.45));
        var keycapBg = StudioPaletteTokens.ToHex(p.Surface3);
        var dragBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.32));
        var progressTrackBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.Surface2, 0.16));

        var padRadius = StudioShapeTokens.PadCornerRadiusPx;
        var pillRadius = StudioShapeTokens.PadPillCornerRadiusPx;

        return $$"""
            .pad {
              display: flex;
              flex-direction: column;
              width: 100%;
              height: 100%;
              background-color: {{p.SurfaceHex}};
              border: 1px solid {{p.BorderHex}};
              border-radius: {{padRadius}}px;
              overflow: hidden;
              font-family: 'Segoe UI';
              color: {{p.TextHex}};
            }
            .pad:hover {
              background-color: {{hoverBg}};
              border-color: {{hoverBorder}};
            }
            .pad:active {
              background-color: {{pressBg}};
              border-color: {{p.AccentHex}};
            }
            .pad.focused {
              background-color: {{hoverBg}};
              border: 2px solid {{p.AccentHex}};
            }
            .pad.empty {
              background-color: {{emptyBg}};
              border: 1px dashed {{p.BorderStrongHex}};
              color: {{p.MutedHex}};
            }
            .pad.empty:hover {
              border-color: {{p.AccentHex}};
              background-color: {{p.SurfaceHex}};
            }
            .pad.empty:active {
              border-color: {{p.AccentHex}};
              background-color: {{pressBg}};
            }
            .pad.empty.focused {
              border: 2px dashed {{p.AccentHex}};
              background-color: {{p.SurfaceHex}};
            }
            .pad.playing {
              background-color: {{playingBg}};
              border: 2px solid {{p.AccentHex}};
            }
            .pad.playing:hover {
              background-color: {{playingHoverBg}};
              border: 2px solid {{p.AccentHex}};
            }
            .pad.playing:active {
              background-color: {{playingPressBg}};
              border: 2px solid {{p.AccentHex}};
            }
            .pad.playing.focused {
              background-color: {{playingHoverBg}};
              border: 2px solid {{focusPlayingBorder}};
            }
            .pad.drag-hover {
              background-color: {{dragBg}};
              border: 2px solid {{p.AccentHex}};
            }
            .pad.dimmed,
            .pad.dimmed:hover,
            .pad.dimmed:active,
            .pad.dimmed.focused {
              background-color: {{emptyBg}};
              border: 1px solid {{p.BorderHex}};
              color: {{p.MutedHex}};
              opacity: 0.36;
            }
            .pad.dimmed .pad-title,
            .pad.dimmed .hotkey-pill,
            .pad.dimmed .cat-name,
            .pad.dimmed .duration,
            .pad.dimmed .action-play {
              color: {{p.MutedHex}};
            }
            .pad.dimmed .hotkey-pill {
              background-color: {{emptyBg}};
              border-color: {{p.BorderHex}};
            }
            .pad.dimmed .cat-dot {
              background-color: {{p.MutedHex}};
            }
            .pad.dimmed .progress-bar {
              background-color: transparent;
            }
            .pad-inner {
              display: flex;
              flex-direction: column;
              justify-content: space-between;
              flex-grow: 1;
              padding: 9px 12px 7px 12px;
            }
            .top-row {
              display: flex;
              flex-direction: row;
              justify-content: space-between;
              align-items: center;
              min-height: 22px;
            }
            .hotkey-pill {
              font-family: 'Consolas';
              font-size: 10.5px;
              font-weight: bold;
              color: {{p.SecondaryHex}};
              background-color: {{keycapBg}};
              border: 1px solid {{p.BorderStrongHex}};
              border-radius: {{pillRadius}}px;
              padding: 2px 8px;
            }
            .pad.playing .hotkey-pill {
              color: {{p.AccentHex}};
              background-color: {{playingKeycapBg}};
              border-color: {{p.AccentHex}};
            }
            .wave {
              display: flex;
              flex-direction: row;
              align-items: center;
              justify-content: flex-end;
              height: 22px;
            }
            .wb {
              width: 3px;
              min-height: 4px;
              border-radius: 2px;
              background-color: {{p.AccentHex}};
              margin-left: 2px;
            }
            .cat-tag {
              display: flex;
              flex-direction: row;
              align-items: center;
            }
            .cat-dot {
              width: 7px;
              height: 7px;
              border-radius: 4px;
              background-color: {{p.AccentHex}};
              margin-right: 5px;
            }
            .cat-name {
              font-size: 10px;
              color: {{p.MutedHex}};
              white-space: nowrap;
              overflow: hidden;
              text-overflow: ellipsis;
            }
            .empty-plus {
              font-family: 'Consolas';
              font-size: 13px;
              font-weight: bold;
              color: {{p.MutedHex}};
            }
            .bottom-row {
              display: flex;
              flex-direction: row;
              justify-content: space-between;
              align-items: center;
              margin-top: 6px;
            }
            .pad-title {
              flex-grow: 1;
              font-size: 14.5px;
              font-weight: bold;
              color: {{p.TextHex}};
              white-space: nowrap;
              overflow: hidden;
              text-overflow: ellipsis;
              margin-right: 8px;
            }
            .pad.empty .pad-title {
              font-size: 12.5px;
              font-weight: normal;
              color: {{p.MutedHex}};
            }
            .pad.dimmed .pad-title {
              color: {{p.MutedHex}};
            }
            .bottom-right {
              display: flex;
              flex-direction: row;
              align-items: center;
              flex-shrink: 0;
            }
            .duration {
              font-family: 'Consolas';
              font-size: 10.5px;
              color: {{p.MutedHex}};
              margin-right: 7px;
            }
            .pad.playing .duration {
              color: {{p.AccentHex}};
              font-weight: bold;
            }
            .action-icon {
              font-size: 10.5px;
              font-weight: bold;
            }
            .action-play {
              color: {{p.MutedHex}};
            }
            .pad:hover .action-play {
              color: {{p.TextHex}};
            }
            .action-stop {
              color: {{p.AccentHex}};
              font-size: 12px;
            }
            .action-hidden {
              display: none;
            }
            .progress-rail {
              display: flex;
              flex-direction: row;
              height: 3px;
              padding: 0px;
            }
            .progress-track {
              flex-grow: 1;
              height: 3px;
              background-color: transparent;
              overflow: hidden;
            }
            .progress-track.track-active {
              background-color: {{progressTrackBg}};
            }
            .progress-bar {
              height: 3px;
              background-color: {{p.AccentHex}};
            }
            .progress-bar.progress-idle {
              display: none;
            }
            .progress-bar.progress-active {
              width: 100%;
              background-color: {{p.AccentHex}};
            }
            """;
    }

    public async Task RefreshDataAsync()
    {
        var categories = await _categoryService.GetAllAsync();
        var slots = await _soundboardService.GetAllSlotsAsync();

        _categories = categories;
        _htmlTemplateCache.Clear();
        RebuildCategoryFilterPills();
        _tileView.TileHtmlTemplate.Styles = BuildTileCssStyles(_palette);

        var slotMap = slots.ToDictionary(s => s.SlotNumber);

        _pads.RaiseListChangedEvents = false;
        try
        {
            _pads.Clear();
            _padBySlot.Clear();

            for (var i = 1; i <= 12; i++)
            {
                var slot = slotMap.TryGetValue(i, out var existing)
                    ? existing
                    : new SoundboardSlot
                    {
                        SlotNumber = i,
                        HotkeyChord = $"F{i}",
                        MobileFavoriteRank = i <= 3 ? i : null
                    };

                var vm = SoundboardPadViewModel.FromSlot(
                    slot,
                    _palette,
                    _audioEngine.IsSlotPlaying(i),
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == i,
                    _focusedSlotNumber == i);

                _pads.Add(vm);
                _padBySlot[i] = vm;
            }
        }
        finally
        {
            _pads.RaiseListChangedEvents = true;
            _pads.ResetBindings();
        }

        RecalculateTileSize();
        EnsureWaveTimerState();
        SoundboardChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task TriggerSlotByHotkeyAsync(int slotNumber)
    {
        if (slotNumber < 1 || slotNumber > 12)
        {
            return;
        }

        await TogglePlaySlotAsync(slotNumber);
    }

    public async Task EditSelectedSlotAsync()
    {
        var slotNum = _selectedSlotNumber ?? 1;
        await OpenSlotAssignDialogAsync(slotNum, allowSlotPicker: true);
    }

    public async Task AssignTrackToSlotWithDialogAsync(AudioTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);

        var targetSlot = _pads.FirstOrDefault(p => !p.IsAssigned)?.SlotNumber
            ?? _selectedSlotNumber
            ?? 1;

        var existingSlot = await _soundboardService.GetSlotByNumberAsync(targetSlot)
            ?? new SoundboardSlot { SlotNumber = targetSlot, HotkeyChord = $"F{targetSlot}" };

        var previewSlot = new SoundboardSlot
        {
            Id = existingSlot.Id,
            SlotNumber = existingSlot.SlotNumber,
            AudioTrackId = track.Id,
            AudioTrack = track,
            CustomLabel = existingSlot.CustomLabel,
            HotkeyChord = existingSlot.HotkeyChord,
            Volume = track.DefaultVolume,
            TriggersDucking = existingSlot.TriggersDucking,
            Loop = existingSlot.Loop,
            AccentColorHex = existingSlot.AccentColorHex,
            MobileFavoriteRank = existingSlot.MobileFavoriteRank
        };

        await OpenSlotAssignDialogAsync(targetSlot, previewSlot);
    }

    public async Task StopAllAsync()
    {
        try
        {
            await _soundboardService.StopAllAsync();
            foreach (var pad in _pads)
            {
                pad.UpdatePlayback(
                    false,
                    0,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == pad.SlotNumber,
                    _focusedSlotNumber == pad.SlotNumber);
            }

            EnsureWaveTimerState();
            _tileView.RefreshData();
            _notifications.ShowWarning("Tüm Sesler Durduruldu", "Aktif soundboard oynatmaları kesildi.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Durdurma Hatası", ex.Message);
        }
    }

    public void ApplyLanguage()
    {
        UpdateEditModeVisuals();

        _menuAssignItem.Caption = StudioLocalizationManager.TM("soundboard.menu.assign");
        _menuPlayStopItem.Caption = StudioLocalizationManager.TM("soundboard.menu.play_stop");
        _menuToggleDuckingItem.Caption = StudioLocalizationManager.TM("soundboard.menu.ducking_toggle");
        _menuToggleLoopItem.Caption = StudioLocalizationManager.TM("soundboard.menu.loop_toggle");
        _menuClearSlotItem.Caption = StudioLocalizationManager.TM("soundboard.menu.clear");

        RebuildCategoryFilterPills();

        foreach (var pad in _pads)
        {
            pad.RefreshLocalizedStrings();
        }

        _tileView.RefreshData();
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        _headerPanel.Appearance.BackColor = _palette.Background;
        _headerPanel.Appearance.Options.UseBackColor = true;
        foreach (Control c in _headerPanel.Controls)
        {
            c.BackColor = _palette.Background;
        }
        _filterFlow.BackColor = _palette.Background;

        UpdateEditModeVisuals();

        _gridControl.BackColor = _palette.Background;
        _tileView.Appearance.EmptySpace.BackColor = _palette.Background;
        _tileView.Appearance.EmptySpace.Options.UseBackColor = true;
        _htmlTemplateCache.Clear();
        _tileView.TileHtmlTemplate.Styles = BuildTileCssStyles(_palette);

        UpdateFilterButtonStyles();
        UpdateContextMenuIcons();

        foreach (var pad in _pads)
        {
            pad.ReapplyVisualState(
                _palette,
                _selectedCategoryFilterId,
                _dragHoverSlotNumber == pad.SlotNumber,
                _focusedSlotNumber == pad.SlotNumber);
        }

        _tileView.RefreshData();
    }

    private void UpdateContextMenuIcons()
    {
        _menuAssignItem.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Accent);
        _menuPlayStopItem.ImageOptions.SvgImage = StudioSvgIcons.Get("play", _palette.Text);
        _menuToggleDuckingItem.ImageOptions.SvgImage = StudioSvgIcons.Get("effects", _palette.Amber);
        _menuToggleLoopItem.ImageOptions.SvgImage = StudioSvgIcons.Get("music", _palette.Text);
        _menuClearSlotItem.ImageOptions.SvgImage = StudioSvgIcons.Get("delete", _palette.Danger);
    }

    private void RebuildCategoryFilterPills()
    {
        _filterFlow.SuspendLayout();
        try
        {
            foreach (var old in _filterButtons)
            {
                old.Dispose();
            }

            _filterButtons.Clear();
            _filterFlow.Controls.Clear();

            AddFilterPill(StudioLocalizationManager.T("soundboard.filter_all"), null);
            foreach (var cat in _categories.Take(5))
            {
                AddFilterPill(cat.Name, cat.Id);
            }

            UpdateFilterButtonStyles();
        }
        finally
        {
            _filterFlow.ResumeLayout();
        }
    }

    private void AddFilterPill(string caption, int? categoryId)
    {
        var displayCaption = caption.Replace("&", "&&");
        var tabFont = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        var btn = new SimpleButton
        {
            Text = displayCaption,
            Tag = categoryId,
            Height = 28,
            AutoWidthInLayoutControl = true,
            Width = Math.Max(74, TextRenderer.MeasureText(caption, tabFont).Width + 30),
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.Appearance.Font = tabFont;
        btn.Appearance.Options.UseFont = true;
        btn.Click += (_, _) =>
        {
            _selectedCategoryFilterId = categoryId;
            UpdateFilterButtonStyles();
            foreach (var pad in _pads)
            {
                pad.ReapplyVisualState(
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == pad.SlotNumber,
                    _focusedSlotNumber == pad.SlotNumber);
            }

            _tileView.RefreshData();
        };

        _filterButtons.Add(btn);
        _filterFlow.Controls.Add(btn);
    }

    private void UpdateFilterButtonStyles()
    {
        foreach (var btn in _filterButtons)
        {
            var id = btn.Tag as int?;
            var isSelected = id == _selectedCategoryFilterId;
            StudioThemeManager.StyleButton(
                btn,
                _palette,
                isPrimary: isSelected,
                cornerRadiusLogicalPx: StudioShapeTokens.ButtonCornerRadiusPx);
        }
    }

    private void RecalculateTileSize()
    {
        if (_gridControl.ClientSize.Width <= 100 || _gridControl.ClientSize.Height <= 100)
        {
            return;
        }

        var availW = _gridControl.ClientSize.Width - (OuterPadding * 2) - 24;
        var availH = _gridControl.ClientSize.Height - (OuterPadding + 16);

        var tileW = Math.Max(140, (availW - (TileGap * (GridColumns - 1))) / GridColumns);
        var tileH = Math.Max(64, (availH - (TileGap * (GridRows - 1))) / GridRows);

        var target = new Size(tileW, tileH);
        if (_tileView.OptionsTiles.ItemSize != target)
        {
            _tileView.OptionsTiles.ItemSize = target;
            _tileView.RefreshData();
        }
    }

    private void OnTileFocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        if (_gridControl.ContainsFocus)
        {
            UpdateFocusedSlotFromGrid();
        }
    }

    private void UpdateFocusedSlotFromGrid()
    {
        if (!_gridControl.ContainsFocus ||
            !StudioThemeManager.ShouldShowKeyboardFocusRing(_gridControl) ||
            _tileView.FocusedRowHandle < 0)
        {
            SetFocusedSlot(null);
            return;
        }

        if (_tileView.GetRow(_tileView.FocusedRowHandle) is SoundboardPadViewModel pad)
        {
            _selectedSlotNumber = pad.SlotNumber;
            SetFocusedSlot(pad.SlotNumber);
        }
        else
        {
            SetFocusedSlot(null);
        }
    }

    private void SetFocusedSlot(int? slotNumber)
    {
        if (_focusedSlotNumber == slotNumber)
        {
            return;
        }

        var prev = _focusedSlotNumber;
        _focusedSlotNumber = slotNumber;

        if (prev.HasValue && _padBySlot.TryGetValue(prev.Value, out var prevPad))
        {
            prevPad.ReapplyVisualState(
                _palette,
                _selectedCategoryFilterId,
                _dragHoverSlotNumber == prev.Value,
                isFocused: false);
            RefreshPadRow(prev.Value);
        }

        if (slotNumber.HasValue && _padBySlot.TryGetValue(slotNumber.Value, out var nextPad))
        {
            nextPad.ReapplyVisualState(
                _palette,
                _selectedCategoryFilterId,
                _dragHoverSlotNumber == slotNumber.Value,
                isFocused: true);
            RefreshPadRow(slotNumber.Value);
        }
    }

    private async void OnGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space)
        {
            return;
        }

        if (_tileView.FocusedRowHandle < 0 ||
            _tileView.GetRow(_tileView.FocusedRowHandle) is not SoundboardPadViewModel pad)
        {
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
        _selectedSlotNumber = pad.SlotNumber;

        if (_isEditMode)
        {
            await OpenSlotAssignDialogAsync(pad.SlotNumber);
            return;
        }

        if (IsPadBlockedByCategoryFilter(pad))
        {
            return;
        }

        if (!pad.IsAssigned)
        {
            await OpenSlotAssignDialogAsync(pad.SlotNumber);
            return;
        }

        await TogglePlaySlotAsync(pad.SlotNumber);
    }

    private async void OnTileItemClick(object? sender, TileViewItemClickEventArgs e)
    {
        if (e.Item is null)
        {
            return;
        }

        var pad = _tileView.GetRow(e.Item.RowHandle) as SoundboardPadViewModel;
        if (pad is null)
        {
            return;
        }

        _selectedSlotNumber = pad.SlotNumber;

        if (_isEditMode)
        {
            await OpenSlotAssignDialogAsync(pad.SlotNumber);
            return;
        }

        if (IsPadBlockedByCategoryFilter(pad))
        {
            return;
        }

        if (!pad.IsAssigned)
        {
            await OpenSlotAssignDialogAsync(pad.SlotNumber);
            return;
        }

        await TogglePlaySlotAsync(pad.SlotNumber);
    }

    private void OnGridMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        var hit = _tileView.CalcHitInfo(e.Location);
        if (!hit.InItem || hit.RowHandle < 0)
        {
            return;
        }

        var pad = _tileView.GetRow(hit.RowHandle) as SoundboardPadViewModel;
        if (pad is null)
        {
            return;
        }

        _contextPad = pad;
        _selectedSlotNumber = pad.SlotNumber;

        _menuPlayStopItem.Enabled = pad.IsAssigned;
        _menuPlayStopItem.Caption = pad.IsPlaying
            ? StudioLocalizationManager.TM("soundboard.menu.stop")
            : StudioLocalizationManager.TM("soundboard.menu.play");
        _menuToggleDuckingItem.Enabled = pad.IsAssigned;
        _menuToggleDuckingItem.Caption = pad.Slot.TriggersDucking
            ? StudioLocalizationManager.TM("soundboard.menu.ducking_off")
            : StudioLocalizationManager.TM("soundboard.menu.ducking_on");
        _menuToggleLoopItem.Enabled = pad.IsAssigned;
        _menuToggleLoopItem.Caption = pad.Slot.Loop
            ? StudioLocalizationManager.TM("soundboard.menu.loop_off")
            : StudioLocalizationManager.TM("soundboard.menu.loop_on");
        _menuClearSlotItem.Enabled = pad.IsAssigned;

        _slotPopupMenu.ShowPopup(_gridControl.PointToScreen(e.Location));
    }

    private async Task TogglePlaySlotAsync(int slotNumber)
    {
        if (!_padBySlot.TryGetValue(slotNumber, out var pad))
        {
            return;
        }

        if (IsPadBlockedByCategoryFilter(pad) && !_audioEngine.IsSlotPlaying(slotNumber))
        {
            return;
        }

        if (!pad.IsAssigned)
        {
            _notifications.ShowInfo($"Slot {pad.SlotCode}", "Bu slot boş. Ses atamak için tıklayın veya sürükleyin.");
            return;
        }

        try
        {
            if (_audioEngine.IsSlotPlaying(slotNumber))
            {
                await _soundboardService.StopSlotAsync(slotNumber);
                pad.UpdatePlayback(
                    false,
                    0,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == slotNumber,
                    _focusedSlotNumber == slotNumber);
                EnsureWaveTimerState();
                RefreshPadRow(slotNumber);
            }
            else
            {
                await _soundboardService.TriggerSlotAsync(slotNumber);
                pad.UpdatePlayback(
                    true,
                    2,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == slotNumber,
                    _focusedSlotNumber == slotNumber);
                pad.AdvanceAnimation(_waveTick);
                EnsureWaveTimerState();
                RefreshPadRow(slotNumber);
                SoundboardChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError($"Slot {pad.SlotCode} Oynatılamadı", ex.Message);
        }
    }

    private async Task OpenSlotAssignDialogAsync(int slotNumber, SoundboardSlot? prefilledSlot = null, bool allowSlotPicker = false)
    {
        try
        {
            IReadOnlyList<SoundboardSlot>? allSlots = allowSlotPicker
                ? await _soundboardService.GetAllSlotsAsync()
                : null;

            var slot = prefilledSlot
                ?? allSlots?.FirstOrDefault(s => s.SlotNumber == slotNumber)
                ?? await _soundboardService.GetSlotByNumberAsync(slotNumber)
                ?? new SoundboardSlot { SlotNumber = slotNumber, HotkeyChord = $"F{slotNumber}" };

            var tracks = await _trackService.GetAllAsync();
            using var dialog = new SlotAssignDialog(slot, tracks, _palette, allSlots);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            var targetSlotNumber = dialog.SelectedSlotNumber;
            _selectedSlotNumber = targetSlotNumber;

            if (dialog.SelectedTrackId.HasValue)
            {
                var updated = await _soundboardService.AssignTrackAsync(
                    targetSlotNumber,
                    dialog.SelectedTrackId.Value,
                    overwrite: true,
                    customLabel: dialog.CustomLabel);

                updated.Volume = dialog.SlotVolume;
                updated.TriggersDucking = dialog.TriggersDucking;
                updated.Loop = dialog.Loop;
                updated.HotkeyChord = dialog.HotkeyChord;
                await _soundboardService.UpdateSlotSettingsAsync(updated);

                await RefreshDataAsync();
                _notifications.ShowSuccess(
                    "Slot Güncellendi",
                    $"Slot {targetSlotNumber:00} ({updated.HotkeyChord}) → {updated.DisplayLabel}");
            }
            else
            {
                await ClearSlotAsync(targetSlotNumber);
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Slot Atama Hatası", ex.Message);
        }
    }

    private async Task ToggleSlotFlagAsync(int slotNumber, bool toggleDucking)
    {
        try
        {
            var slot = await _soundboardService.GetSlotByNumberAsync(slotNumber);
            if (slot is null)
            {
                return;
            }

            if (toggleDucking)
            {
                slot.TriggersDucking = !slot.TriggersDucking;
            }
            else
            {
                slot.Loop = !slot.Loop;
            }

            await _soundboardService.UpdateSlotSettingsAsync(slot);
            await RefreshDataAsync();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Slot Güncelleme Hatası", ex.Message);
        }
    }

    private async Task ClearSlotAsync(int slotNumber)
    {
        try
        {
            await _soundboardService.ClearSlotAsync(slotNumber);
            await RefreshDataAsync();
            _notifications.ShowInfo("Slot Temizlendi", $"Slot {slotNumber:00} boşaltıldı.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Slot Temizleme Hatası", ex.Message);
        }
    }

    private void OnGridDragEnter(object? sender, DragEventArgs e)
    {
        if (ExtractAudioTrack(e.Data) is not null)
        {
            e.Effect = DragDropEffects.Copy;
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void OnGridDragOver(object? sender, DragEventArgs e)
    {
        var track = ExtractAudioTrack(e.Data);
        if (track is null)
        {
            e.Effect = DragDropEffects.None;
            SetDragHoverSlot(null);
            return;
        }

        var pt = _gridControl.PointToClient(new Point(e.X, e.Y));
        var hit = _tileView.CalcHitInfo(pt);
        if (hit.InItem && hit.RowHandle >= 0 && _tileView.GetRow(hit.RowHandle) is SoundboardPadViewModel pad)
        {
            e.Effect = DragDropEffects.Copy;
            SetDragHoverSlot(pad.SlotNumber);
        }
        else
        {
            e.Effect = DragDropEffects.None;
            SetDragHoverSlot(null);
        }
    }

    private void OnGridDragLeave(object? sender, EventArgs e)
    {
        SetDragHoverSlot(null);
    }

    private async void OnGridDragDrop(object? sender, DragEventArgs e)
    {
        var hoveredSlot = _dragHoverSlotNumber;
        SetDragHoverSlot(null);

        var track = ExtractAudioTrack(e.Data);
        if (track is null)
        {
            return;
        }

        var pt = _gridControl.PointToClient(new Point(e.X, e.Y));
        var hit = _tileView.CalcHitInfo(pt);
        var slotNumber = hoveredSlot;

        if (hit.InItem && hit.RowHandle >= 0 && _tileView.GetRow(hit.RowHandle) is SoundboardPadViewModel pad)
        {
            slotNumber = pad.SlotNumber;
        }

        if (!slotNumber.HasValue)
        {
            return;
        }

        try
        {
            var assigned = await _soundboardService.AssignTrackAsync(slotNumber.Value, track.Id, overwrite: true);
            await RefreshDataAsync();
            _notifications.ShowSuccess(
                "Sürükle & Bırak Başarılı",
                $"'{track.Title}' → Slot {assigned.SlotNumber:00} ({assigned.HotkeyChord}) atandı.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Sürükle & Bırak Hatası", ex.Message);
        }
    }

    private static AudioTrack? ExtractAudioTrack(IDataObject? data)
    {
        if (data is null)
        {
            return null;
        }

        if (data.GetDataPresent(typeof(AudioTrack)))
        {
            return data.GetData(typeof(AudioTrack)) as AudioTrack;
        }

        foreach (var format in data.GetFormats())
        {
            if (data.GetData(format) is AudioTrack track)
            {
                return track;
            }
        }

        return null;
    }

    private void SetDragHoverSlot(int? slotNumber)
    {
        if (_dragHoverSlotNumber == slotNumber)
        {
            return;
        }

        var prev = _dragHoverSlotNumber;
        _dragHoverSlotNumber = slotNumber;

        if (prev.HasValue && _padBySlot.TryGetValue(prev.Value, out var prevPad))
        {
            prevPad.ReapplyVisualState(_palette, _selectedCategoryFilterId, isDragHover: false, isFocused: _focusedSlotNumber == prev.Value);
            RefreshPadRow(prev.Value);
        }

        if (slotNumber.HasValue && _padBySlot.TryGetValue(slotNumber.Value, out var nextPad))
        {
            nextPad.ReapplyVisualState(_palette, _selectedCategoryFilterId, isDragHover: true, isFocused: _focusedSlotNumber == slotNumber.Value);
            RefreshPadRow(slotNumber.Value);
        }
    }

    private void OnEngineSlotUpdated(object? sender, SlotPlaybackStateDto state)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke((Action)(() =>
            {
                if (IsDisposed || !_padBySlot.TryGetValue(state.SlotNumber, out var pad))
                {
                    return;
                }

                var percent = state.IsPlaying
                    ? Math.Clamp((int)Math.Round(state.ProgressRatio * 100f), 0, 100)
                    : 0;

                pad.UpdatePlayback(
                    state.IsPlaying,
                    percent,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == state.SlotNumber,
                    _focusedSlotNumber == state.SlotNumber,
                    fromEngine: true);
                EnsureWaveTimerState();
                RefreshPadRow(state.SlotNumber);
            }));
        }
        catch
        {
            // Ignore during shutdown.
        }
    }

    private void EnsureWaveTimerState()
    {
        var anyPlaying = _pads.Any(p => p.IsPlaying);
        if (anyPlaying && !_waveTimer.Enabled)
        {
            _waveTimer.Start();
        }
        else if (!anyPlaying && _waveTimer.Enabled)
        {
            _waveTimer.Stop();
        }
    }

    private void OnWaveTimerTick(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            _waveTimer.Stop();
            return;
        }

        _waveTick++;
        var anyPlaying = false;

        foreach (var pad in _pads)
        {
            if (!pad.IsPlaying)
            {
                continue;
            }

            anyPlaying = true;
            pad.AdvanceAnimation(_waveTick);
            RefreshPadRow(pad.SlotNumber);
        }

        if (!anyPlaying)
        {
            _waveTimer.Stop();
        }
    }

    private void RefreshPadRow(int slotNumber)
    {
        var rowHandle = slotNumber - 1;
        if (rowHandle >= 0 && rowHandle < _pads.Count)
        {
            _tileView.RefreshRow(rowHandle);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _waveTimer.Stop();
            _waveTimer.Tick -= OnWaveTimerTick;
            _waveTimer.Dispose();
            _audioEngine.SlotStateChanged -= OnEngineSlotUpdated;
            _audioEngine.SlotProgressChanged -= OnEngineSlotUpdated;
            _slotPopupMenu.Dispose();
            _barManager.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Data-bound view model representing one horizontal card tile in <see cref="TileView"/>
    /// with 11-bar live animated waveform heights and smooth playback progress.
    /// </summary>
    public sealed class SoundboardPadViewModel : INotifyPropertyChanged
    {
        private string _stateClass = "empty";
        private string _stripClass = "strip-empty";
        private string _stripColorHex = "#26262C";
        private string _progressTrackClass = "track-idle";
        private string _progressClass = "progress-idle";
        private string _actionIconClass = "action-hidden";
        private string _actionIconGlyph = string.Empty;
        private int _progressPercent;
        private bool _isPlaying;
        private DateTime _playStartedUtc;
        private double _durationSeconds;
        private bool _hasEngineProgress;

        private int _wave1 = 6;
        private int _wave2 = 10;
        private int _wave3 = 16;
        private int _wave4 = 12;
        private int _wave5 = 18;
        private int _wave6 = 14;
        private int _wave7 = 20;
        private int _wave8 = 13;
        private int _wave9 = 17;
        private int _wave10 = 9;
        private int _wave11 = 6;

        public SoundboardSlot Slot { get; private set; } = new();
        public int SlotNumber { get; private set; }
        public string SlotCode { get; private set; } = "01";
        public string Title { get; private set; } = string.Empty;
        public string CategoryName { get; private set; } = string.Empty;
        public string CategoryColorHex { get; private set; } = "#10B981";
        public int? CategoryId { get; private set; }
        public string HotkeyChord { get; private set; } = "F1";
        public string KeycapText { get; private set; } = "F1";
        public string DurationText { get; private set; } = string.Empty;
        public string FavoriteSymbol { get; private set; } = string.Empty;
        public string FavClass { get; private set; } = "fav-hidden";
        public string StatusBadges { get; private set; } = string.Empty;
        public string BadgeClass { get; private set; } = "meta-hidden";
        public bool IsAssigned { get; private set; }

        public int Wave1 { get => _wave1; private set { _wave1 = value; OnPropertyChanged(); } }
        public int Wave2 { get => _wave2; private set { _wave2 = value; OnPropertyChanged(); } }
        public int Wave3 { get => _wave3; private set { _wave3 = value; OnPropertyChanged(); } }
        public int Wave4 { get => _wave4; private set { _wave4 = value; OnPropertyChanged(); } }
        public int Wave5 { get => _wave5; private set { _wave5 = value; OnPropertyChanged(); } }
        public int Wave6 { get => _wave6; private set { _wave6 = value; OnPropertyChanged(); } }
        public int Wave7 { get => _wave7; private set { _wave7 = value; OnPropertyChanged(); } }
        public int Wave8 { get => _wave8; private set { _wave8 = value; OnPropertyChanged(); } }
        public int Wave9 { get => _wave9; private set { _wave9 = value; OnPropertyChanged(); } }
        public int Wave10 { get => _wave10; private set { _wave10 = value; OnPropertyChanged(); } }
        public int Wave11 { get => _wave11; private set { _wave11 = value; OnPropertyChanged(); } }

        public string ActionIconClass
        {
            get => _actionIconClass;
            private set { _actionIconClass = value; OnPropertyChanged(); }
        }

        public string ActionIconGlyph
        {
            get => _actionIconGlyph;
            private set { _actionIconGlyph = value; OnPropertyChanged(); }
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            private set { _isPlaying = value; OnPropertyChanged(); }
        }

        public int ProgressPercent
        {
            get => _progressPercent;
            private set { _progressPercent = value; OnPropertyChanged(); }
        }

        public string StateClass
        {
            get => _stateClass;
            private set { _stateClass = value; OnPropertyChanged(); }
        }

        public string StripClass
        {
            get => _stripClass;
            private set { _stripClass = value; OnPropertyChanged(); }
        }

        public string StripColorHex
        {
            get => _stripColorHex;
            private set { _stripColorHex = value; OnPropertyChanged(); }
        }

        public string ProgressTrackClass
        {
            get => _progressTrackClass;
            private set { _progressTrackClass = value; OnPropertyChanged(); }
        }

        public string ProgressClass
        {
            get => _progressClass;
            private set { _progressClass = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public static SoundboardPadViewModel FromSlot(
            SoundboardSlot slot,
            StudioPalette palette,
            bool isPlaying,
            int? activeCategoryFilterId,
            bool isDragHover,
            bool isFocused = false)
        {
            var isAssigned = slot.IsAssigned && slot.AudioTrack is not null;
            var track = slot.AudioTrack;
            var categoryColor = slot.AccentColorHex
                ?? track?.Category?.ColorHex
                ?? palette.AccentHex;

            var favSymbol = slot.MobileFavoriteShape switch
            {
                MobileFavoriteShape.Triangle => "▲",
                MobileFavoriteShape.Square => "■",
                MobileFavoriteShape.Star => "★",
                _ => string.Empty
            };

            var hotkey = string.IsNullOrWhiteSpace(slot.HotkeyChord) ? $"F{slot.SlotNumber}" : slot.HotkeyChord;
            var keycap = string.IsNullOrEmpty(favSymbol) ? hotkey : $"{favSymbol} {hotkey}";

            var badges = new List<string>(2);
            if (isAssigned && slot.TriggersDucking)
            {
                badges.Add("DUCK");
            }

            if (isAssigned && slot.Loop)
            {
                badges.Add("LOOP");
            }

            var durationText = isAssigned && track is not null
                ? FormatDuration(track.DurationSeconds)
                : string.Empty;

            var vm = new SoundboardPadViewModel
            {
                Slot = slot,
                SlotNumber = slot.SlotNumber,
                SlotCode = $"{slot.SlotNumber:00}",
                IsAssigned = isAssigned,
                Title = isAssigned ? slot.DisplayLabel : StudioLocalizationManager.T("soundboard.empty_title"),
                CategoryName = isAssigned
                    ? (track?.Category?.Name ?? StudioLocalizationManager.T("common.general"))
                    : StudioLocalizationManager.T("soundboard.empty_subtitle"),
                CategoryColorHex = categoryColor,
                CategoryId = track?.CategoryId,
                HotkeyChord = hotkey,
                KeycapText = keycap,
                DurationText = durationText,
                _durationSeconds = track?.DurationSeconds ?? 0,
                FavoriteSymbol = favSymbol,
                FavClass = string.IsNullOrEmpty(favSymbol) ? "fav-hidden" : "fav-pill",
                StatusBadges = string.Join(" · ", badges),
                BadgeClass = badges.Count > 0 ? "meta-badge" : "meta-hidden"
            };

            vm.UpdatePlayback(isPlaying, isPlaying ? 2 : 0, palette, activeCategoryFilterId, isDragHover, isFocused);
            return vm;
        }

        public void RefreshLocalizedStrings()
        {
            if (!IsAssigned)
            {
                Title = StudioLocalizationManager.T("soundboard.empty_title");
                CategoryName = StudioLocalizationManager.T("soundboard.empty_subtitle");
                DurationText = string.Empty;
            }
            else if (Slot.AudioTrack?.Category is null)
            {
                CategoryName = StudioLocalizationManager.T("common.general");
            }

            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(CategoryName));
            OnPropertyChanged(nameof(DurationText));
        }

        public void UpdatePlayback(
            bool isPlaying,
            int progressPercent,
            StudioPalette palette,
            int? activeCategoryFilterId,
            bool isDragHover,
            bool isFocused = false,
            bool fromEngine = false)
        {
            var wasPlaying = _isPlaying;
            IsPlaying = isPlaying;

            if (isPlaying)
            {
                if (!wasPlaying)
                {
                    _playStartedUtc = DateTime.UtcNow;
                    _hasEngineProgress = false;
                }

                if (fromEngine && progressPercent > 0)
                {
                    _hasEngineProgress = true;
                    ProgressPercent = Math.Clamp(progressPercent, 0, 100);
                }
                else if (!_hasEngineProgress)
                {
                    ProgressPercent = Math.Clamp(progressPercent, 0, 100);
                }
            }
            else
            {
                _hasEngineProgress = false;
                ProgressPercent = 0;
            }

            ProgressTrackClass = isPlaying ? "track-active" : "track-idle";
            ProgressClass = isPlaying ? "progress-active" : "progress-idle";

            if (!IsAssigned)
            {
                ActionIconClass = "action-hidden";
                ActionIconGlyph = string.Empty;
            }
            else if (isPlaying)
            {
                ActionIconClass = "action-icon action-stop";
                ActionIconGlyph = "■";
            }
            else
            {
                ActionIconClass = "action-icon action-play";
                ActionIconGlyph = "▶";
            }

            ReapplyVisualState(palette, activeCategoryFilterId, isDragHover, isFocused);
        }

        public void AdvanceAnimation(int tick)
        {
            if (!_isPlaying)
            {
                return;
            }

            var phase = (tick * 0.42) + (SlotNumber * 0.77);
            Wave1 = ComputeBarHeight(0, phase);
            Wave2 = ComputeBarHeight(1, phase);
            Wave3 = ComputeBarHeight(2, phase);
            Wave4 = ComputeBarHeight(3, phase);
            Wave5 = ComputeBarHeight(4, phase);
            Wave6 = ComputeBarHeight(5, phase);
            Wave7 = ComputeBarHeight(6, phase);
            Wave8 = ComputeBarHeight(7, phase);
            Wave9 = ComputeBarHeight(8, phase);
            Wave10 = ComputeBarHeight(9, phase);
            Wave11 = ComputeBarHeight(10, phase);

            // Smoothly advance progress between engine callbacks when duration is known
            if (!_hasEngineProgress && _durationSeconds > 0.1)
            {
                var elapsed = (DateTime.UtcNow - _playStartedUtc).TotalSeconds;
                var pct = (int)Math.Clamp(Math.Round((elapsed / _durationSeconds) * 100.0), 0, 100);
                if (pct != _progressPercent)
                {
                    ProgressPercent = pct;
                }
            }
        }

        private static int ComputeBarHeight(int barIndex, double phase)
        {
            // Center-weighted organic spectrum envelope (4px .. 20px)
            var envelope = Math.Sin(Math.PI * (barIndex + 1) / 12.0);
            var primary = 0.5 + 0.5 * Math.Sin((phase * 1.15) + (barIndex * 0.72));
            var harmonic = 0.5 + 0.5 * Math.Cos((phase * 1.85) - (barIndex * 1.18));
            var energy = (primary * 0.62) + (harmonic * 0.38);
            var height = 4.0 + (16.0 * (0.28 + 0.72 * envelope) * energy);
            return Math.Clamp((int)Math.Round(height), 4, 20);
        }

        public void ReapplyVisualState(
            StudioPalette palette,
            int? activeCategoryFilterId,
            bool isDragHover,
            bool isFocused = false)
        {
            var isDimmed = activeCategoryFilterId.HasValue
                && (!IsAssigned || CategoryId != activeCategoryFilterId.Value);

            string baseState;
            if (isDragHover)
            {
                baseState = "drag-hover";
                StripColorHex = palette.AccentHex;
                StripClass = "strip-accent";
            }
            else if (IsPlaying)
            {
                baseState = "playing";
                StripColorHex = palette.AccentHex;
                StripClass = "strip-accent";
            }
            else if (!IsAssigned)
            {
                baseState = "empty";
                StripColorHex = palette.BorderHex;
                StripClass = "strip-empty";
            }
            else if (isDimmed)
            {
                baseState = "dimmed";
                StripColorHex = palette.BorderStrongHex;
                StripClass = "strip-dimmed";
            }
            else
            {
                baseState = "assigned";
                StripColorHex = CategoryColorHex;
                StripClass = CategoryId.HasValue ? $"strip-cat-{CategoryId.Value}" : "strip-accent";
            }

            StateClass = isFocused && !isDragHover ? $"{baseState} focused" : baseState;
        }

        private static string FormatDuration(double seconds)
        {
            if (seconds <= 0)
            {
                return "00:00";
            }

            var totalSeconds = Math.Max(1, (int)Math.Round(seconds));
            var ts = TimeSpan.FromSeconds(totalSeconds);
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
