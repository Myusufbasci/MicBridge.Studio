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
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// 4x3 Stream Deck-style 12-pad soundboard built on DevExpress GridControl + TileView
/// using native HTML &amp; CSS templates, right-click PopupMenu, Drag &amp; Drop assignment,
/// and live playback progress indicators.
/// </summary>
public sealed class SoundboardPanelControl : XtraUserControl, IStudioThemeAware
{
    private const int GridColumns = 4;
    private const int GridRows = 3;
    private const int TileGap = 12;
    private const int OuterPadding = 14;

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
    private readonly Dictionary<string, DevExpress.Utils.Html.HtmlTemplate> _htmlTemplateCache = new(StringComparer.Ordinal);
    private StudioPalette _palette = StudioThemeManager.CurrentPalette;

    // Header UI
    private readonly PanelControl _headerPanel;
    private readonly LabelControl _titleLabel;
    private readonly LabelControl _favoritesLegendLabel;
    private readonly FlowLayoutPanel _filterFlow;
    private readonly SimpleButton _panicStopButton;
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

        // 1. Two-row compact header bar (zero overlap at any width)
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 88,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 8, 14, 6)
        };

        var topHeaderRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(0)
        };

        var leftHeaderStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 4, 12, 0),
            Margin = new Padding(0)
        };

        _titleLabel = new LabelControl
        {
            Text = "SOUNDBOARD  (12 PAD)",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 4, 14, 0)
        };
        _titleLabel.Appearance.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        _titleLabel.Appearance.Options.UseFont = true;

        _favoritesLegendLabel = new LabelControl
        {
            Text = "MOBİL FAVORİLER:  ▲ F1   ■ F2   ★ F3",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(11, 4, 11, 4),
            Margin = new Padding(0, 1, 10, 0)
        };
        _favoritesLegendLabel.Appearance.Font = new Font("Consolas", 8f, FontStyle.Bold);
        _favoritesLegendLabel.Appearance.Options.UseFont = true;

        leftHeaderStack.Controls.Add(_titleLabel);
        leftHeaderStack.Controls.Add(_favoritesLegendLabel);

        var panicFont = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        const string panicCaption = "TÜMÜNÜ DURDUR (ESC)";
        _panicStopButton = new SimpleButton
        {
            Dock = DockStyle.Right,
            Width = Math.Max(208, TextRenderer.MeasureText(panicCaption, panicFont).Width + 52),
            Text = panicCaption,
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                ImageToTextIndent = 8,
                SvgImageSize = new Size(16, 16)
            }
        };
        _panicStopButton.Appearance.Font = panicFont;
        _panicStopButton.Appearance.Options.UseFont = true;
        _panicStopButton.Click += async (_, _) => await StopAllAsync();

        topHeaderRow.Controls.Add(leftHeaderStack);
        topHeaderRow.Controls.Add(_panicStopButton);

        _filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 6, 0, 2),
            Margin = new Padding(0),
            AutoScroll = false
        };

        _headerPanel.Controls.Add(_filterFlow);
        _headerPanel.Controls.Add(topHeaderRow);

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

        // 3. Right-click PopupMenu
        _barManager = new BarManager { Form = this };
        _slotPopupMenu = new PopupMenu(_barManager);

        _menuAssignItem = new BarButtonItem(_barManager, "Ses Ata / Düzenle...");
        _menuPlayStopItem = new BarButtonItem(_barManager, "Çal / Durdur");
        _menuToggleDuckingItem = new BarButtonItem(_barManager, "Ducking Aç / Kapa");
        _menuToggleLoopItem = new BarButtonItem(_barManager, "Döngü (Loop) Aç / Kapa");
        _menuClearSlotItem = new BarButtonItem(_barManager, "Slotu Temizle");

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
        _tileView.OptionsTiles.Padding = new Padding(OuterPadding, 6, OuterPadding, OuterPadding);
        _tileView.OptionsTiles.ItemPadding = new Padding(0);
        _tileView.OptionsTiles.ItemSize = new Size(210, 156);
        _tileView.OptionsTiles.ScrollMode = TileControlScrollMode.ScrollBar;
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
        var key = $"{_palette.Mode}|{_palette.AccentHex}|{pad.StripColorHex}|{pad.StateClass}|{pad.FavClass}|{pad.BadgeClass}|{pad.ProgressClass}|{pad.ProgressPercent}";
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

    private static string BuildPadHtmlForState(SoundboardPadViewModel pad) => $$"""
        <div class="pad {{pad.StateClass}}">
          <div class="strip-wrap">
            <div class="strip"></div>
          </div>
          <div class="pad-inner">
            <div class="top-row">
              <div class="slot-left">
                <span class="slot-code">${SlotCode}</span>
                <span class="{{pad.FavClass}}">${FavoriteSymbol}</span>
              </div>
              <span class="hotkey-pill">${HotkeyChord}</span>
            </div>
            <div class="center-block">
              <div class="pad-title">${Title}</div>
              <div class="pad-sub">${CategoryName}</div>
            </div>
            <div class="bottom-row">
              <span class="duration">${DurationText}</span>
              <span class="{{pad.BadgeClass}}">${StatusBadges}</span>
            </div>
          </div>
          <div class="progress-rail">
            <div class="progress-track {{pad.ProgressTrackClass}}">
              <div class="progress-bar {{pad.ProgressClass}}"></div>
            </div>
          </div>
        </div>
        """;

    private string BuildPadCssForState(StudioPalette p, SoundboardPadViewModel pad)
    {
        var baseCss = BuildTileCssStyles(p);
        var stripColor = pad.StripColorHex;
        var progWidth = pad.IsPlaying ? Math.Clamp(pad.ProgressPercent, 6, 100) : 0;
        var extra = $$"""

            .strip {
              background-color: {{stripColor}};
            }
            .progress-bar.progress-active {
              width: {{progWidth}}%;
              background-color: {{p.AccentHex}};
            }
            """;
        return baseCss + extra;
    }

    private static string BuildTileHtmlTemplate() => """
        <div class="pad ${StateClass}">
          <div class="strip-wrap">
            <div class="strip ${StripClass}"></div>
          </div>
          <div class="pad-inner">
            <div class="top-row">
              <div class="slot-left">
                <span class="slot-code">${SlotCode}</span>
                <span class="${FavClass}">${FavoriteSymbol}</span>
              </div>
              <span class="hotkey-pill">${HotkeyChord}</span>
            </div>
            <div class="center-block">
              <div class="pad-title">${Title}</div>
              <div class="pad-sub">${CategoryName}</div>
            </div>
            <div class="bottom-row">
              <span class="duration">${DurationText}</span>
              <span class="${BadgeClass}">${StatusBadges}</span>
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
        var emptyBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Background, p.Surface, 0.55));
        var hoverBg = StudioPaletteTokens.ToHex(p.Surface2);
        var pressBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.Surface3, 0.14));
        var hoverBorder = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.BorderStrong, 0.25));
        var focusPlayingBorder = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Text, p.Accent, 0.45));
        var keycapBg = StudioPaletteTokens.ToHex(p.Surface3);
        var favBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.22));
        var badgeBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Amber, p.Surface2, 0.22));
        var dragBg = StudioPaletteTokens.ToHex(p.AccentSurfaceTint(0.32));
        var progressTrackBg = StudioPaletteTokens.ToHex(StudioPaletteTokens.Blend(p.Accent, p.Surface2, 0.16));

        var padRadius = StudioShapeTokens.PadCornerRadiusPx;
        var stripHeight = StudioShapeTokens.PadStripHeightPx;
        var stripRadius = StudioShapeTokens.PadStripCornerRadiusPx;
        var stripInset = StudioShapeTokens.PadStripHorizontalInsetPx;
        var progressHeight = StudioShapeTokens.PadProgressHeightPx;
        var progressRadius = StudioShapeTokens.PadProgressCornerRadiusPx;
        var pillRadius = StudioShapeTokens.PadPillCornerRadiusPx;
        var badgeRadius = StudioShapeTokens.PadBadgeCornerRadiusPx;

        var catRules = new System.Text.StringBuilder();
        foreach (var cat in _categories)
        {
            catRules.AppendLine($".strip.strip-cat-{cat.Id} {{ background-color: {cat.ColorHex}; }}");
        }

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
            .pad.dimmed {
              background-color: {{emptyBg}};
              border-color: {{p.BorderHex}};
              color: {{p.MutedHex}};
            }
            .pad.dimmed:hover {
              border-color: {{p.BorderStrongHex}};
            }
            .strip-wrap {
              display: flex;
              flex-direction: row;
              padding: 8px {{stripInset}}px 0px {{stripInset}}px;
            }
            .strip {
              flex-grow: 1;
              height: {{stripHeight}}px;
              border-radius: {{stripRadius}}px;
              background-color: {{p.AccentHex}};
            }
            .strip.strip-empty {
              background-color: {{p.BorderHex}};
            }
            .strip.strip-dimmed {
              background-color: {{p.BorderStrongHex}};
            }
            .strip.strip-accent {
              background-color: {{p.AccentHex}};
            }
            {{catRules}}
            .pad-inner {
              display: flex;
              flex-direction: column;
              justify-content: space-between;
              flex-grow: 1;
              padding: 8px {{stripInset}}px 7px {{stripInset}}px;
            }
            .top-row {
              display: flex;
              flex-direction: row;
              justify-content: space-between;
              align-items: center;
            }
            .slot-left {
              display: flex;
              flex-direction: row;
              align-items: center;
            }
            .slot-code {
              font-family: 'Consolas';
              font-size: 11px;
              font-weight: bold;
              color: {{p.MutedHex}};
              margin-right: 6px;
            }
            .pad.playing .slot-code {
              color: {{p.AccentHex}};
            }
            .fav-pill {
              font-size: 11px;
              font-weight: bold;
              color: {{p.AccentHex}};
              background-color: {{favBg}};
              border-radius: {{pillRadius}}px;
              padding: 1px 6px;
            }
            .fav-hidden {
              display: none;
            }
            .hotkey-pill {
              font-family: 'Consolas';
              font-size: 10px;
              font-weight: bold;
              color: {{p.SecondaryHex}};
              background-color: {{keycapBg}};
              border: 1px solid {{p.BorderStrongHex}};
              border-radius: {{pillRadius}}px;
              padding: 2px 7px;
            }
            .pad.playing .hotkey-pill {
              color: {{p.AccentHex}};
              border-color: {{p.AccentHex}};
            }
            .center-block {
              display: flex;
              flex-direction: column;
              justify-content: center;
              padding-top: 4px;
              padding-bottom: 4px;
            }
            .pad-title {
              font-size: 13.5px;
              font-weight: bold;
              color: {{p.TextHex}};
              white-space: normal;
              overflow: hidden;
              text-overflow: ellipsis;
            }
            .pad.empty .pad-title {
              font-size: 12px;
              font-weight: normal;
              color: {{p.MutedHex}};
            }
            .pad.dimmed .pad-title {
              color: {{p.MutedHex}};
            }
            .pad-sub {
              font-size: 10.5px;
              color: {{p.SecondaryHex}};
              margin-top: 3px;
              overflow: hidden;
              text-overflow: ellipsis;
            }
            .pad.empty .pad-sub {
              font-size: 10px;
              color: {{p.MutedHex}};
            }
            .bottom-row {
              display: flex;
              flex-direction: row;
              justify-content: space-between;
              align-items: center;
            }
            .duration {
              font-family: 'Consolas';
              font-size: 10px;
              color: {{p.MutedHex}};
            }
            .pad.playing .duration {
              color: {{p.AccentHex}};
              font-weight: bold;
            }
            .meta-badge {
              font-family: 'Consolas';
              font-size: 9px;
              font-weight: bold;
              color: {{p.AmberHex}};
              background-color: {{badgeBg}};
              border-radius: {{badgeRadius}}px;
              padding: 1px 6px;
            }
            .meta-hidden {
              display: none;
            }
            .progress-rail {
              display: flex;
              flex-direction: row;
              padding: 0px {{stripInset}}px 8px {{stripInset}}px;
            }
            .progress-track {
              flex-grow: 1;
              height: {{progressHeight}}px;
              border-radius: {{progressRadius}}px;
              background-color: transparent;
              overflow: hidden;
            }
            .progress-track.track-active {
              background-color: {{progressTrackBg}};
            }
            .progress-bar {
              height: {{progressHeight}}px;
              border-radius: {{progressRadius}}px;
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
        await OpenSlotAssignDialogAsync(slotNum);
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

            _tileView.RefreshData();
            _notifications.ShowWarning("Tüm Sesler Durduruldu", "Aktif soundboard oynatmaları kesildi.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Durdurma Hatası", ex.Message);
        }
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

        _titleLabel.Appearance.ForeColor = _palette.Text;
        _titleLabel.Appearance.Options.UseForeColor = true;

        StudioThemeManager.StylePillLabel(
            _favoritesLegendLabel,
            _palette.AccentSurfaceTint(0.16),
            _palette.Accent,
            StudioPaletteTokens.Blend(_palette.Accent, _palette.Border, 0.35),
            StudioShapeTokens.PillCornerRadiusPx);

        StudioThemeManager.StyleButton(
            _panicStopButton,
            _palette,
            isDanger: true,
            cornerRadiusLogicalPx: StudioShapeTokens.ProminentButtonCornerRadiusPx);
        _panicStopButton.ImageOptions.SvgImage = StudioSvgIcons.Get("panic", Color.White);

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

            AddFilterPill("Tümü", null);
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

        var availW = _gridControl.ClientSize.Width - (OuterPadding * 2) - 4;
        var availH = _gridControl.ClientSize.Height - 24;

        var tileW = Math.Max(148, (availW - (TileGap * (GridColumns - 1))) / GridColumns);
        var tileH = Math.Max(110, (availH - (TileGap * (GridRows - 1))) / GridRows);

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
        _menuPlayStopItem.Caption = pad.IsPlaying ? "Durdur" : "Çal";
        _menuToggleDuckingItem.Enabled = pad.IsAssigned;
        _menuToggleDuckingItem.Caption = pad.Slot.TriggersDucking ? "Ducking Kapat" : "Ducking Aç";
        _menuToggleLoopItem.Enabled = pad.IsAssigned;
        _menuToggleLoopItem.Caption = pad.Slot.Loop ? "Döngüyü (Loop) Kapat" : "Döngü (Loop) Aç";
        _menuClearSlotItem.Enabled = pad.IsAssigned;

        _slotPopupMenu.ShowPopup(_gridControl.PointToScreen(e.Location));
    }

    private async Task TogglePlaySlotAsync(int slotNumber)
    {
        if (!_padBySlot.TryGetValue(slotNumber, out var pad))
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
                RefreshPadRow(slotNumber);
            }
            else
            {
                await _soundboardService.TriggerSlotAsync(slotNumber);
                pad.UpdatePlayback(
                    true,
                    10,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == slotNumber,
                    _focusedSlotNumber == slotNumber);
                RefreshPadRow(slotNumber);
                SoundboardChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError($"Slot {pad.SlotCode} Oynatılamadı", ex.Message);
        }
    }

    private async Task OpenSlotAssignDialogAsync(int slotNumber, SoundboardSlot? prefilledSlot = null)
    {
        try
        {
            var slot = prefilledSlot
                ?? await _soundboardService.GetSlotByNumberAsync(slotNumber)
                ?? new SoundboardSlot { SlotNumber = slotNumber, HotkeyChord = $"F{slotNumber}" };

            var tracks = await _trackService.GetAllAsync();
            using var dialog = new SlotAssignDialog(slot, tracks, _palette);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            if (dialog.SelectedTrackId.HasValue)
            {
                var updated = await _soundboardService.AssignTrackAsync(
                    slotNumber,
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
                    $"Slot {slotNumber:00} ({updated.HotkeyChord}) → {updated.DisplayLabel}");
            }
            else
            {
                await ClearSlotAsync(slotNumber);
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
                    ? Math.Clamp((int)Math.Round(state.ProgressRatio * 100f), 4, 100)
                    : 0;

                pad.UpdatePlayback(
                    state.IsPlaying,
                    percent,
                    _palette,
                    _selectedCategoryFilterId,
                    _dragHoverSlotNumber == state.SlotNumber,
                    _focusedSlotNumber == state.SlotNumber);
                RefreshPadRow(state.SlotNumber);
            }));
        }
        catch
        {
            // Ignore during shutdown.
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
            _audioEngine.SlotStateChanged -= OnEngineSlotUpdated;
            _audioEngine.SlotProgressChanged -= OnEngineSlotUpdated;
            _slotPopupMenu.Dispose();
            _barManager.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Data-bound view model representing one Stream Deck tile in <see cref="TileView"/>.
    /// </summary>
    public sealed class SoundboardPadViewModel : INotifyPropertyChanged
    {
        private string _stateClass = "empty";
        private string _stripClass = "strip-empty";
        private string _stripColorHex = "#26262C";
        private string _progressTrackClass = "track-idle";
        private string _progressClass = "progress-idle";
        private int _progressPercent;
        private bool _isPlaying;

        public SoundboardSlot Slot { get; private set; } = new();
        public int SlotNumber { get; private set; }
        public string SlotCode { get; private set; } = "01";
        public string Title { get; private set; } = string.Empty;
        public string CategoryName { get; private set; } = string.Empty;
        public string CategoryColorHex { get; private set; } = "#10B981";
        public int? CategoryId { get; private set; }
        public string HotkeyChord { get; private set; } = "F1";
        public string DurationText { get; private set; } = string.Empty;
        public string FavoriteSymbol { get; private set; } = string.Empty;
        public string FavClass { get; private set; } = "fav-hidden";
        public string StatusBadges { get; private set; } = string.Empty;
        public string BadgeClass { get; private set; } = "meta-hidden";
        public bool IsAssigned { get; private set; }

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
                : "Sürükle / Tıkla";

            var vm = new SoundboardPadViewModel
            {
                Slot = slot,
                SlotNumber = slot.SlotNumber,
                SlotCode = $"{slot.SlotNumber:00}",
                IsAssigned = isAssigned,
                Title = isAssigned ? slot.DisplayLabel : "Boş Slot",
                CategoryName = isAssigned
                    ? (track?.Category?.Name ?? "Genel")
                    : "Ses atamak için sürükle veya sağ tıkla",
                CategoryColorHex = categoryColor,
                CategoryId = track?.CategoryId,
                HotkeyChord = string.IsNullOrWhiteSpace(slot.HotkeyChord) ? $"F{slot.SlotNumber}" : slot.HotkeyChord,
                DurationText = durationText,
                FavoriteSymbol = favSymbol,
                FavClass = string.IsNullOrEmpty(favSymbol) ? "fav-hidden" : "fav-pill",
                StatusBadges = string.Join(" · ", badges),
                BadgeClass = badges.Count > 0 ? "meta-badge" : "meta-hidden"
            };

            vm.UpdatePlayback(isPlaying, isPlaying ? 12 : 0, palette, activeCategoryFilterId, isDragHover, isFocused);
            return vm;
        }

        public void UpdatePlayback(
            bool isPlaying,
            int progressPercent,
            StudioPalette palette,
            int? activeCategoryFilterId,
            bool isDragHover,
            bool isFocused = false)
        {
            IsPlaying = isPlaying;
            ProgressPercent = isPlaying ? Math.Clamp(progressPercent, 0, 100) : 0;
            ProgressTrackClass = isPlaying ? "track-active" : "track-idle";
            ProgressClass = isPlaying ? "progress-active" : "progress-idle";
            ReapplyVisualState(palette, activeCategoryFilterId, isDragHover, isFocused);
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
                return "0:00";
            }

            var ts = TimeSpan.FromSeconds(seconds);
            return ts.TotalMinutes >= 1
                ? $"{(int)ts.TotalMinutes}:{ts.Seconds:00}"
                : $"0:{Math.Max(1, (int)Math.Round(ts.TotalSeconds)):00}";
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
