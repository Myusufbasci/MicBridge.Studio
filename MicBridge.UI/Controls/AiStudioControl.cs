using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraSplashScreen;
using DevExpress.XtraTab;
using MicBridge.Business.AI;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// AI Studio workspace featuring all 3 required AI scenarios:
/// (1) Natural-language Voice DSP Preset generator with live parameter preview &amp; save/apply,
/// (2) Semantic Soundboard Search with confidence scores &amp; one-click playback,
/// (3) Automatic Category &amp; Tag suggester persisting directly to SQLite.
/// </summary>
public class AiStudioControl : XtraUserControl, IStudioThemeAware, IStudioLanguageAware
{
    private readonly IAiAssistantService _aiService;
    private readonly IVoicePresetService _presetService;
    private readonly IAudioTrackService _trackService;
    private readonly ICategoryService _categoryService;
    private readonly IAudioEngineService _audioEngine;
    private readonly INotificationService _notifications;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private IReadOnlyList<AudioTrack> _tracks = Array.Empty<AudioTrack>();
    private IReadOnlyList<Category> _categories = Array.Empty<Category>();

    // Header
    private PanelControl _headerPanel = null!;
    private LabelControl _headerTitle = null!;
    private SimpleButton _btnTabTags = null!;
    private SimpleButton _btnTabVoiceGen = null!;
    private int _activeAiTabIndex;
    private XtraTabControl _tabControl = null!;
    private XtraTabPage _tabPreset = null!;
    private XtraTabPage _tabSearch = null!;
    private XtraTabPage _tabTags = null!;
    private XtraTabPage _tabVoiceGen = null!;

    // Tab 1: Voice Preset Generator
    private PanelControl _presetInputCard = null!;
    private PanelControl _presetResultCard = null!;
    private LabelControl _presetPromptLabel = null!;
    private LabelControl _presetExamplesLabel = null!;
    private MemoEdit _presetPromptEdit = null!;
    private SimpleButton _btnGeneratePreset = null!;
    private SimpleButton _btnOfflinePreset = null!;
    private readonly List<SimpleButton> _chipButtons = new();
    private LabelControl _presetNameLabel = null!;
    private LabelControl _presetDescLabel = null!;
    private SimpleButton _btnApplySavePreset = null!;
    private readonly List<DspMetricRow> _dspRows = new();
    private AiPresetSuggestionDto? _currentPresetSuggestion;

    // Tab 2: Semantic Search
    private PanelControl _searchTopCard = null!;
    private PanelControl _searchMatchCard = null!;
    private LabelControl _searchPromptLabel = null!;
    private TextEdit _searchPromptEdit = null!;
    private SimpleButton _btnSemanticSearch = null!;
    private SimpleButton _btnOfflineSearch = null!;
    private GridControl _searchResultsGrid = null!;
    private GridView _searchResultsView = null!;
    private GridColumn _colSearchConfidence = null!;
    private GridColumn _colSearchTrack = null!;
    private GridColumn _colSearchReason = null!;
    private GridColumn _colSearchSlot = null!;
    private LabelControl _matchTitleLabel = null!;
    private LabelControl _matchReasonLabel = null!;
    private LabelControl _matchConfidencePill = null!;
    private SimpleButton _btnPlayMatched = null!;
    private AiSearchResultDto? _selectedMatch;

    // Tab 3: Batch Auto Tag & Category Suggester
    private PanelControl _tagInputCard = null!;
    private PanelControl _tagResultCard = null!;
    private LabelControl _tagSelectLabel = null!;
    private SimpleButton _btnTagSelectAll = null!;
    private SimpleButton _btnTagClearSelection = null!;
    private GridControl _tagTracksGrid = null!;
    private GridView _tagTracksView = null!;
    private GridColumn _colTagTitle = null!;
    private GridColumn _colTagCategory = null!;
    private GridColumn _colTagExisting = null!;
    private SimpleButton _btnSuggestTags = null!;
    private SimpleButton _btnOfflineTags = null!;
    private LabelControl _tagSelectionCountLabel = null!;
    private LabelControl _tagResultHeaderLabel = null!;
    private GridControl _tagResultsGrid = null!;
    private GridView _tagResultsView = null!;
    private GridColumn _colTagResTrack = null!;
    private GridColumn _colTagResCategory = null!;
    private GridColumn _colTagResTags = null!;
    private GridColumn _colTagResRationale = null!;
    private LabelControl _tagResultStatusLabel = null!;
    private SimpleButton _btnApplyTagsToTrack = null!;
    private List<TagTrackRow> _tagTrackRows = new();
    private readonly SimpleButton _removeSuggestion = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _clearTags = new() { Dock = DockStyle.Fill };
    private System.ComponentModel.BindingList<TagSuggestionRow> _tagSuggestionRows = new();

    // Tab 4: AI Voice Clip Generator (TTS)
    private PanelControl _voiceGenInputCard = null!;
    private PanelControl _voiceGenResultCard = null!;
    private LabelControl _voiceGenPromptLabel = null!;
    private MemoEdit _voiceGenPromptEdit = null!;
    private LabelControl _voiceGenVoiceLabel = null!;
    private ComboBoxEdit _voiceGenVoiceCombo = null!;
    private LabelControl _voiceGenExamplesLabel = null!;
    private readonly List<SimpleButton> _voiceGenChipButtons = new();
    private SimpleButton _btnGenerateVoiceClip = null!;
    private LabelControl _voiceGenResultHeaderLabel = null!;
    private LabelControl _voiceGenTitleLabel = null!;
    private TextEdit _voiceGenTitleEdit = null!;
    private LabelControl _voiceGenSummaryLabel = null!;
    private SimpleButton _btnPreviewVoiceClip = null!;
    private SimpleButton _btnSaveVoiceClip = null!;
    private SimpleButton _btnSaveAndAssignVoiceClip = null!;
    private AiAudioGenerationDto? _currentVoiceClip;
    private AudioTrack? _savedVoiceTrack;

    public event EventHandler<VoicePreset>? PresetApplied;
    public event EventHandler<AudioTrack>? TrackGenerated;
    public event EventHandler<AudioTrack>? TrackAssignRequested;

    public AiStudioControl(
        IAiAssistantService aiService,
        IVoicePresetService presetService,
        IAudioTrackService trackService,
        ICategoryService categoryService,
        IAudioEngineService audioEngine,
        INotificationService notifications)
    {
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _presetService = presetService ?? throw new ArgumentNullException(nameof(presetService));
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        BuildLayout();
        ApplyLanguage();
        ApplyTheme(StudioThemeManager.CurrentPalette);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(10, 8, 10, 8);

        // Header card with API key status pill
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(12, 6, 12, 6)
        };

        _headerTitle = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 360,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
                TextOptions = { VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        var tabSwitcherFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 1, 0, 0),
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };

        _btnTabTags = new SimpleButton
        {
            Text = "Otomatik Etiketleme",
            Width = 164,
            Height = 32,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnTabTags.Appearance.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
        _btnTabTags.Appearance.Options.UseFont = true;
        _btnTabTags.Click += (_, _) => SwitchAiTab(0);

        _btnTabVoiceGen = new SimpleButton
        {
            Text = "Ses Üretici",
            Width = 128,
            Height = 32,
            Margin = new Padding(0)
        };
        _btnTabVoiceGen.Appearance.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
        _btnTabVoiceGen.Appearance.Options.UseFont = true;
        _btnTabVoiceGen.Click += (_, _) => SwitchAiTab(1);

        tabSwitcherFlow.Controls.Add(_btnTabTags);
        tabSwitcherFlow.Controls.Add(_btnTabVoiceGen);

        _headerPanel.Controls.Add(tabSwitcherFlow);
        _headerPanel.Controls.Add(_headerTitle);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent };

        // 2-Tab AI Workspace (Otomatik Etiketleme + Ses Üretici; native sharp headers hidden in favor of always-rounded pills)
        _tabControl = new XtraTabControl
        {
            Dock = DockStyle.Fill,
            ShowTabHeader = DefaultBoolean.False
        };

        _tabPreset = new XtraTabPage();
        BuildPresetGeneratorTab(_tabPreset);

        _tabSearch = new XtraTabPage();
        BuildSemanticSearchTab(_tabSearch);

        _tabTags = new XtraTabPage();
        BuildAutoTagTab(_tabTags);

        _tabVoiceGen = new XtraTabPage { Text = "Ses Üretici" };
        BuildVoiceGeneratorTab(_tabVoiceGen);

        _tabControl.TabPages.AddRange(new[] { _tabTags, _tabVoiceGen });
        _activeAiTabIndex = 0;
        _tabControl.SelectedTabPageIndex = 0;

        Controls.Add(_tabControl);
        Controls.Add(spacer);
        Controls.Add(_headerPanel);
    }

    private void BuildPresetGeneratorTab(XtraTabPage page)
    {
        page.Padding = new Padding(8);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        // Left: Prompt input & quick chips
        _presetInputCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _presetPromptLabel = CreateSectionLabel(string.Empty);
        leftLayout.Controls.Add(_presetPromptLabel, 0, 0);

        _presetPromptEdit = new MemoEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 6) };
        leftLayout.Controls.Add(_presetPromptEdit, 0, 1);

        _presetExamplesLabel = CreateMutedLabel(string.Empty);
        leftLayout.Controls.Add(_presetExamplesLabel, 0, 2);

        var chipsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 2, 0, 0),
            Margin = new Padding(0)
        };
        var chipKeys = new[]
        {
            "ai.preset.chip_1",
            "ai.preset.chip_2",
            "ai.preset.chip_3",
            "ai.preset.chip_4"
        };
        foreach (var key in chipKeys)
        {
            var chipKey = key;
            var chip = new SimpleButton
            {
                Tag = chipKey,
                AutoWidthInLayoutControl = true,
                Width = 152,
                Height = 28,
                Margin = new Padding(0, 0, 6, 6)
            };
            chip.Click += (_, _) => _presetPromptEdit.Text = StudioLocalizationManager.T(chipKey);
            _chipButtons.Add(chip);
            chipsFlow.Controls.Add(chip);
        }
        leftLayout.Controls.Add(chipsFlow, 0, 3);

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };

        _btnGeneratePreset = new SimpleButton { Text = "Profil Üret", Width = 170, Height = 34, Margin = new Padding(0, 0, 8, 0) };
        _btnGeneratePreset.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnGeneratePreset.Click += async (_, _) => await GeneratePresetAsync(forceOffline: false);

        _btnOfflinePreset = new SimpleButton { Text = "Hızlı Önizleme", Width = 148, Height = 34, Margin = new Padding(0) };
        _btnOfflinePreset.Click += async (_, _) => await GeneratePresetAsync(forceOffline: true);

        actionsFlow.Controls.Add(_btnGeneratePreset);
        actionsFlow.Controls.Add(_btnOfflinePreset);
        leftLayout.Controls.Add(actionsFlow, 0, 4);

        _presetInputCard.Controls.Add(leftLayout);
        grid.Controls.Add(_presetInputCard, 0, 0);

        // Right: Live DSP parameter visualization & Apply/Save
        _presetResultCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(10, 0, 0, 0) };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _presetNameLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Henüz bir profil üretilmedi",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold)
            }
        };
        rightLayout.Controls.Add(_presetNameLabel, 0, 0);

        _presetDescLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "İstediğiniz ses tonunu yazıp profil oluşturun.",
            Appearance =
            {
                Font = new Font("Segoe UI", 8.75f),
                TextOptions = { WordWrap = WordWrap.Wrap }
            }
        };
        rightLayout.Controls.Add(_presetDescLabel, 0, 1);

        var metricsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 6,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 2, 0, 2),
            Margin = new Padding(0)
        };
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));

        var metricSpecs = new (string Label, float Min, float Max, string Unit)[]
        {
            ("Pitch Shift", -12f, 12f, "st"),
            ("Noise Gate", -90f, 0f, "dB"),
            ("EQ Bas", -18f, 18f, "dB"),
            ("EQ Orta", -18f, 18f, "dB"),
            ("EQ Tiz", -18f, 18f, "dB"),
            ("Limiter", -24f, 0f, "dB")
        };

        for (var i = 0; i < metricSpecs.Length; i++)
        {
            metricsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / metricSpecs.Length));
            var spec = metricSpecs[i];

            var lbl = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = spec.Label,
                Appearance =
                {
                    Font = new Font("Segoe UI Semibold", 8.75f),
                    TextOptions = { VAlignment = VertAlignment.Center }
                }
            };

            var bar = new ProgressBarControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 4, 6, 4),
                MinimumSize = new Size(60, 12)
            };
            bar.Properties.Minimum = 0;
            bar.Properties.Maximum = 100;
            bar.Properties.ShowTitle = false;
            bar.EditValue = 50;

            var valLbl = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "0.0 " + spec.Unit,
                Appearance =
                {
                    Font = new Font("Consolas", 9f, FontStyle.Bold),
                    TextOptions = { HAlignment = HorzAlignment.Far, VAlignment = VertAlignment.Center }
                }
            };

            metricsTable.Controls.Add(lbl, 0, i);
            metricsTable.Controls.Add(bar, 1, i);
            metricsTable.Controls.Add(valLbl, 2, i);
            _dspRows.Add(new DspMetricRow(lbl, bar, valLbl, spec.Min, spec.Max, spec.Unit));
        }

        rightLayout.Controls.Add(metricsTable, 0, 2);

        _btnApplySavePreset = new SimpleButton
        {
            Text = "Stüdyoya Uygula && Kaydet",
            Dock = DockStyle.Right,
            Width = 210,
            Height = 34,
            Enabled = false
        };
        _btnApplySavePreset.Click += async (_, _) => await ApplyAndSavePresetAsync();

        var applyRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 0) };
        applyRow.Controls.Add(_btnApplySavePreset);
        rightLayout.Controls.Add(applyRow, 0, 3);

        _presetResultCard.Controls.Add(rightLayout);
        grid.Controls.Add(_presetResultCard, 1, 0);

        page.Controls.Add(grid);
    }

    private void BuildSemanticSearchTab(XtraTabPage page)
    {
        page.Padding = new Padding(8);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));

        // Top search bar card
        _searchTopCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(10) };
        var searchLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        searchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        searchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _searchPromptLabel = CreateSectionLabel(string.Empty);
        searchLayout.Controls.Add(_searchPromptLabel, 0, 0);
        searchLayout.SetColumnSpan(_searchPromptLabel, 3);

        _searchPromptEdit = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 0) };
        _searchPromptEdit.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await RunSemanticSearchAsync(forceOffline: false);
            }
        };

        _btnSemanticSearch = new SimpleButton { Dock = DockStyle.Fill, Margin = new Padding(0, 3, 8, 0) };
        _btnSemanticSearch.Click += async (_, _) => await RunSemanticSearchAsync(forceOffline: false);

        _btnOfflineSearch = new SimpleButton { Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 0) };
        _btnOfflineSearch.Click += async (_, _) => await RunSemanticSearchAsync(forceOffline: true);

        searchLayout.Controls.Add(_searchPromptEdit, 0, 1);
        searchLayout.Controls.Add(_btnSemanticSearch, 1, 1);
        searchLayout.Controls.Add(_btnOfflineSearch, 2, 1);
        _searchTopCard.Controls.Add(searchLayout);
        root.Controls.Add(_searchTopCard, 0, 0);

        // Middle results grid
        _searchResultsGrid = new GridControl { Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 10) };
        _searchResultsView = new GridView(_searchResultsGrid);
        _searchResultsGrid.MainView = _searchResultsView;
        _searchResultsView.OptionsBehavior.Editable = false;
        _searchResultsView.OptionsView.ShowGroupPanel = false;
        _searchResultsView.OptionsSelection.EnableAppearanceFocusedCell = false;

        _colSearchConfidence = new GridColumn { FieldName = nameof(SearchResultRow.ConfidenceText), Visible = true, VisibleIndex = 0, Width = 80 };
        _colSearchTrack = new GridColumn { FieldName = nameof(SearchResultRow.TrackTitle), Visible = true, VisibleIndex = 1, Width = 220 };
        _colSearchReason = new GridColumn { FieldName = nameof(SearchResultRow.MatchReason), Visible = true, VisibleIndex = 2, Width = 360 };
        _colSearchSlot = new GridColumn { FieldName = nameof(SearchResultRow.SlotText), Visible = true, VisibleIndex = 3, Width = 72 };
        _searchResultsView.Columns.AddRange(new[] { _colSearchConfidence, _colSearchTrack, _colSearchReason, _colSearchSlot });
        _searchResultsView.FocusedRowChanged += (_, _) => UpdateSelectedMatchCard();
        _searchResultsView.DoubleClick += async (_, _) => await PlaySelectedMatchAsync();
        root.Controls.Add(_searchResultsGrid, 0, 1);

        // Bottom matched track action card
        _searchMatchCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(14) };
        var matchLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        matchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        matchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        matchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        matchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        matchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _matchTitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Eşleşen ses seçilmedi",
            Appearance = { Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold) }
        };

        _matchReasonLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Yukarıdan arama yapın ve sonucu hemen çalmak için seçin.",
            Appearance = { Font = new Font("Segoe UI", 9f), TextOptions = { WordWrap = WordWrap.Wrap } }
        };

        _matchConfidencePill = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "—",
            Appearance =
            {
                Font = new Font("Consolas", 13f, FontStyle.Bold),
                TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center }
            }
        };

        _btnPlayMatched = new SimpleButton
        {
            Text = "Hemen Çal",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 12, 0, 12),
            Enabled = false
        };
        _btnPlayMatched.Click += async (_, _) => await PlaySelectedMatchAsync();

        matchLayout.Controls.Add(_matchTitleLabel, 0, 0);
        matchLayout.Controls.Add(_matchReasonLabel, 0, 1);
        matchLayout.Controls.Add(_matchConfidencePill, 1, 0);
        matchLayout.SetRowSpan(_matchConfidencePill, 2);
        matchLayout.Controls.Add(_btnPlayMatched, 2, 0);
        matchLayout.SetRowSpan(_btnPlayMatched, 2);

        _searchMatchCard.Controls.Add(matchLayout);
        root.Controls.Add(_searchMatchCard, 0, 2);

        page.Controls.Add(root);
    }

    private void BuildAutoTagTab(XtraTabPage page)
    {
        page.Padding = new Padding(8);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        // Left Card: Track Multi-Selector (DevExpress GridControl + CheckBoxRowSelect)
        _tagInputCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        // Top compact header row: label + Select All / Clear buttons
        var leftHeaderRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 4)
        };
        leftHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        leftHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98));
        leftHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));

        _tagSelectLabel = CreateSectionLabel("Kütüphaneden Ses Seçin (1 veya daha fazla)");
        _tagSelectLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _tagSelectLabel.Appearance.Options.UseTextOptions = true;
        leftHeaderRow.Controls.Add(_tagSelectLabel, 0, 0);

        _btnTagSelectAll = new SimpleButton
        {
            Text = "Tümünü Seç",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 1, 4, 1)
        };
        _btnTagSelectAll.Click += (_, _) =>
        {
            _tagTracksView.SelectAll();
            UpdateTagSelectionCount();
        };
        leftHeaderRow.Controls.Add(_btnTagSelectAll, 1, 0);

        _btnTagClearSelection = new SimpleButton
        {
            Text = "Temizle",
            Dock = DockStyle.Fill,
            Margin = new Padding(2, 1, 0, 1)
        };
        _btnTagClearSelection.Click += (_, _) =>
        {
            _tagTracksView.ClearSelection();
            UpdateTagSelectionCount();
        };
        leftHeaderRow.Controls.Add(_btnTagClearSelection, 2, 0);

        leftLayout.Controls.Add(leftHeaderRow, 0, 0);

        // Track multi-select GridControl
        _tagTracksGrid = new GridControl { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 6) };
        _tagTracksView = new GridView(_tagTracksGrid);
        _tagTracksGrid.MainView = _tagTracksView;
        _tagTracksView.OptionsSelection.MultiSelect = true;
        _tagTracksView.OptionsSelection.MultiSelectMode = GridMultiSelectMode.CheckBoxRowSelect;
        _tagTracksView.OptionsSelection.ShowCheckBoxSelectorInColumnHeader = DefaultBoolean.True;
        _tagTracksView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _tagTracksView.OptionsBehavior.Editable = false;
        _tagTracksView.OptionsView.ShowGroupPanel = false;
        _tagTracksView.OptionsFind.AlwaysVisible = false;

        _colTagTitle = new GridColumn { FieldName = nameof(TagTrackRow.Title), Caption = "Başlık", Visible = true, VisibleIndex = 0, Width = 175 };
        _colTagCategory = new GridColumn { FieldName = nameof(TagTrackRow.CategoryName), Caption = "Kategori", Visible = true, VisibleIndex = 1, Width = 110 };
        _colTagExisting = new GridColumn { FieldName = nameof(TagTrackRow.Tags), Caption = "Mevcut Etiketler", Visible = true, VisibleIndex = 2, Width = 165 };
        _tagTracksView.Columns.AddRange(new[] { _colTagTitle, _colTagCategory, _colTagExisting });
        _tagTracksView.SelectionChanged += (_, _) => UpdateTagSelectionCount();
        _tagTracksView.FocusedRowChanged += (_, _) => UpdateTagSelectionCount();

        leftLayout.Controls.Add(_tagTracksGrid, 0, 1);

        // Bottom action row: Etiketle + Hızlı Öner + selected count label
        var leftBottomRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };
        leftBottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168));
        leftBottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        leftBottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _btnSuggestTags = new SimpleButton
        {
            Text = "Etiketle",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnSuggestTags.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnSuggestTags.Click += async (_, _) => await SuggestTagsAsync(forceOffline: false);

        _btnOfflineTags = new SimpleButton
        {
            Text = "Hızlı Öner",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnOfflineTags.Click += async (_, _) => await SuggestTagsAsync(forceOffline: true);

        _tagSelectionCountLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "0 ses seçili",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 8.75f),
                TextOptions = { HAlignment = HorzAlignment.Far, VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        leftBottomRow.Controls.Add(_btnSuggestTags, 0, 0);
        leftBottomRow.Controls.Add(_btnOfflineTags, 1, 0);
        leftBottomRow.Controls.Add(_tagSelectionCountLabel, 2, 0);
        leftLayout.Controls.Add(leftBottomRow, 0, 2);

        _tagInputCard.Controls.Add(leftLayout);
        grid.Controls.Add(_tagInputCard, 0, 0);

        // Right Card: Batch Preview Results Grid + Apply button
        _tagResultCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(10, 0, 0, 0) };
        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        _tagResultHeaderLabel = CreateSectionLabel("Önerilen Kategori ve Etiketler");
        _tagResultHeaderLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _tagResultHeaderLabel.Appearance.Options.UseTextOptions = true;
        rightLayout.Controls.Add(_tagResultHeaderLabel, 0, 0);

        _tagResultsGrid = new GridControl { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 6) };
        _tagResultsView = new GridView(_tagResultsGrid);
        _tagResultsGrid.MainView = _tagResultsView;
        _tagResultsView.OptionsSelection.MultiSelect = true;
        _tagResultsView.OptionsSelection.MultiSelectMode = GridMultiSelectMode.CheckBoxRowSelect;
        _tagResultsView.OptionsSelection.ShowCheckBoxSelectorInColumnHeader = DefaultBoolean.True;
        _tagResultsView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _tagResultsView.OptionsBehavior.Editable = true;
        _tagResultsView.OptionsBehavior.EditorShowMode = EditorShowMode.MouseDown;
        _tagResultsView.OptionsView.ShowGroupPanel = false;
        _tagResultsView.OptionsFind.AlwaysVisible = false;

        _colTagResTrack = new GridColumn { FieldName = nameof(TagSuggestionRow.TrackTitle), Caption = "Ses", Visible = true, VisibleIndex = 0, Width = 140 };
        _colTagResCategory = new GridColumn { FieldName = nameof(TagSuggestionRow.SuggestedCategory), Caption = "Önerilen Kategori", Visible = true, VisibleIndex = 1, Width = 120 };
        _colTagResTags = new GridColumn { FieldName = nameof(TagSuggestionRow.FormattedTags), Caption = "Önerilen Etiketler", Visible = true, VisibleIndex = 2, Width = 165 };
        _colTagResRationale = new GridColumn { FieldName = nameof(TagSuggestionRow.Rationale), Caption = "Durum / Gerekçe", Visible = true, VisibleIndex = 3, Width = 175 };
        _tagResultsView.Columns.AddRange(new[] { _colTagResTrack, _colTagResCategory, _colTagResTags, _colTagResRationale });
        _colTagResTrack.OptionsColumn.AllowEdit = false;
        _colTagResCategory.OptionsColumn.AllowEdit = false;
        _colTagResRationale.OptionsColumn.AllowEdit = false;
        _tagResultsView.SelectionChanged += (_, _) => UpdateTagResultActionState();
        _tagResultsView.FocusedRowChanged += (_, _) => UpdateTagResultActionState();

        var editActions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        editActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        editActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _removeSuggestion.Click += (_, _) => EditFocusedSuggestion(remove: true);
        _clearTags.Click += (_, _) => EditFocusedSuggestion(remove: false);
        editActions.Controls.Add(_removeSuggestion, 0, 0);
        editActions.Controls.Add(_clearTags, 1, 0);
        rightLayout.Controls.Add(editActions, 0, 2);

        rightLayout.Controls.Add(_tagResultsGrid, 0, 1);

        var rightBottomRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };
        rightBottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        rightBottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

        _tagResultStatusLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Soldan ses seçip öneri oluşturun.",
            Appearance =
            {
                Font = new Font("Segoe UI", 8.75f),
                TextOptions = { VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        _btnApplyTagsToTrack = new SimpleButton
        {
            Text = "Seçilenlere Uygula",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 0, 0, 0),
            Enabled = false
        };
        _btnApplyTagsToTrack.Click += async (_, _) => await ApplySuggestedTagsToTrackAsync();

        rightBottomRow.Controls.Add(_tagResultStatusLabel, 0, 0);
        rightBottomRow.Controls.Add(_btnApplyTagsToTrack, 1, 0);
        rightLayout.Controls.Add(rightBottomRow, 0, 3);

        _tagResultCard.Controls.Add(rightLayout);
        grid.Controls.Add(_tagResultCard, 1, 0);

        page.Controls.Add(grid);
    }

    private void BuildVoiceGeneratorTab(XtraTabPage page)
    {
        page.Padding = new Padding(8);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        // Left Card: Script input, voice selector, quick examples, Generate button
        _voiceGenInputCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Color.Transparent
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _voiceGenPromptLabel = CreateSectionLabel("Konuşma Metni ve Tonlama");
        leftLayout.Controls.Add(_voiceGenPromptLabel, 0, 0);

        _voiceGenPromptEdit = new MemoEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 6) };
        _voiceGenPromptEdit.Properties.NullValuePrompt = "Örn: Heyecanlı spiker gibi: Yayın başlıyor, hoş geldiniz!";
        leftLayout.Controls.Add(_voiceGenPromptEdit, 0, 1);

        var voiceRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 2, 0, 4)
        };
        voiceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        voiceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _voiceGenVoiceLabel = CreateMutedLabel("Ses Karakteri:");
        _voiceGenVoiceLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _voiceGenVoiceLabel.Appearance.Options.UseTextOptions = true;
        voiceRow.Controls.Add(_voiceGenVoiceLabel, 0, 0);

        _voiceGenVoiceCombo = new ComboBoxEdit { Dock = DockStyle.Fill };
        _voiceGenVoiceCombo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _voiceGenVoiceCombo.Properties.Items.AddRange(new object[]
        {
            "Puck (Enerjik)",
            "Kore (Net)",
            "Charon (Tok)",
            "Fenrir (Derin)",
            "Aoede (Sıcak)"
        });
        _voiceGenVoiceCombo.SelectedIndex = 0;
        voiceRow.Controls.Add(_voiceGenVoiceCombo, 1, 0);
        leftLayout.Controls.Add(voiceRow, 0, 2);

        _voiceGenExamplesLabel = CreateMutedLabel("Hızlı Örnekler");
        leftLayout.Controls.Add(_voiceGenExamplesLabel, 0, 3);

        var chipsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 2, 0, 0),
            Margin = new Padding(0)
        };

        var examples = new (string Label, string Prompt)[]
        {
            ("Spiker Girişi", "Heyecanlı spiker gibi: Yayın başlıyor, hoş geldiniz!"),
            ("Dramatik Ton", "Dramatik tonla: Hazır mısınız? Başlıyoruz."),
            ("Galibiyet", "Neşeli tonla: Tebrikler, harika bir galibiyet!"),
            ("Askeri Telsiz", "Askeri telsiz tonuyla: Anlaşıldı, göreve hazırız.")
        };

        foreach (var example in examples)
        {
            var promptText = example.Prompt;
            var chip = new SimpleButton
            {
                Text = example.Label,
                ToolTip = promptText,
                AutoWidthInLayoutControl = true,
                Width = 136,
                Height = 28,
                Margin = new Padding(0, 0, 6, 6)
            };
            chip.Click += (_, _) => _voiceGenPromptEdit.Text = promptText;
            _voiceGenChipButtons.Add(chip);
            chipsFlow.Controls.Add(chip);
        }
        leftLayout.Controls.Add(chipsFlow, 0, 4);

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };

        _btnGenerateVoiceClip = new SimpleButton
        {
            Text = "Ses Üret",
            Width = 195,
            Height = 34,
            Margin = new Padding(0)
        };
        _btnGenerateVoiceClip.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnGenerateVoiceClip.Click += async (_, _) => await GenerateVoiceClipAsync();
        actionsFlow.Controls.Add(_btnGenerateVoiceClip);
        leftLayout.Controls.Add(actionsFlow, 0, 5);

        _voiceGenInputCard.Controls.Add(leftLayout);
        grid.Controls.Add(_voiceGenInputCard, 0, 0);

        // Right Card: Generated clip title, metadata summary, Preview / Save / Save & Assign buttons
        _voiceGenResultCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(10, 0, 0, 0) };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _voiceGenResultHeaderLabel = CreateSectionLabel("Üretilen Ses Klibi");
        rightLayout.Controls.Add(_voiceGenResultHeaderLabel, 0, 0);

        _voiceGenTitleLabel = CreateMutedLabel("Klip Başlığı");
        rightLayout.Controls.Add(_voiceGenTitleLabel, 0, 1);

        _voiceGenTitleEdit = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 6),
            Enabled = false
        };
        _voiceGenTitleEdit.Properties.NullValuePrompt = "Üretim sonrası başlık düzenlenebilir...";
        rightLayout.Controls.Add(_voiceGenTitleEdit, 0, 2);

        _voiceGenSummaryLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Henüz bir ses klibi üretilmedi. Soldaki alana metninizi yazıp ses karakteri seçerek üretim başlatın.",
            Appearance =
            {
                Font = new Font("Segoe UI", 9f),
                TextOptions = { WordWrap = WordWrap.Wrap, VAlignment = VertAlignment.Top, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };
        rightLayout.Controls.Add(_voiceGenSummaryLabel, 0, 3);

        var rightActions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };
        rightActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        rightActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        rightActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        _btnPreviewVoiceClip = new SimpleButton
        {
            Text = "Ön Dinle",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 6, 0),
            Enabled = false
        };
        _btnPreviewVoiceClip.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnPreviewVoiceClip.Click += async (_, _) => await PreviewGeneratedVoiceClipAsync();

        _btnSaveVoiceClip = new SimpleButton
        {
            Text = "Kütüphaneye Kaydet",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 6, 0),
            Enabled = false
        };
        _btnSaveVoiceClip.Click += async (_, _) => await SaveGeneratedVoiceClipAsync(assignToSlot: false);

        _btnSaveAndAssignVoiceClip = new SimpleButton
        {
            Text = "Kaydet && Slota Ata",
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Enabled = false
        };
        _btnSaveAndAssignVoiceClip.Click += async (_, _) => await SaveGeneratedVoiceClipAsync(assignToSlot: true);

        rightActions.Controls.Add(_btnPreviewVoiceClip, 0, 0);
        rightActions.Controls.Add(_btnSaveVoiceClip, 1, 0);
        rightActions.Controls.Add(_btnSaveAndAssignVoiceClip, 2, 0);
        rightLayout.Controls.Add(rightActions, 0, 4);

        _voiceGenResultCard.Controls.Add(rightLayout);
        grid.Controls.Add(_voiceGenResultCard, 1, 0);

        page.Controls.Add(grid);
    }

    public async Task RefreshDataAsync()
    {
        try
        {
            var previouslySelectedIds = GetCheckedTagTrackIds();

            _tracks = await _trackService.GetAllAsync();
            _categories = await _categoryService.GetAllAsync();

            var categoryById = _categories.ToDictionary(c => c.Id, c => c.Name);
            _tagTrackRows = _tracks.Select(t => new TagTrackRow
            {
                Track = t,
                CategoryName = t.Category?.Name
                    ?? (categoryById.TryGetValue(t.CategoryId, out var catName) ? catName : "—")
            }).ToList();

            _tagTracksGrid.DataSource = _tagTrackRows;
            _tagTracksView.RefreshData();

            if (previouslySelectedIds.Count > 0)
            {
                _tagTracksView.BeginSelection();
                try
                {
                    _tagTracksView.ClearSelection();
                    for (var i = 0; i < _tagTracksView.DataRowCount; i++)
                    {
                        if (_tagTracksView.GetRow(i) is TagTrackRow row && previouslySelectedIds.Contains(row.Track.Id))
                        {
                            _tagTracksView.SelectRow(i);
                        }
                    }
                }
                finally
                {
                    _tagTracksView.EndSelection();
                }
            }

            UpdateTagSelectionCount();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("AI Stüdyo Verisi Yüklenemedi", ex.Message);
        }
    }

    private async Task GeneratePresetAsync(bool forceOffline)
    {
        var prompt = _presetPromptEdit.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(prompt))
        {
            _notifications.ShowWarning("İstem Gerekli", "Lütfen istediğiniz ses tonunu açıklayın.");
            return;
        }

        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);

            AiPresetSuggestionDto suggestion;
            if (forceOffline || !_aiService.IsApiKeyConfigured)
            {
                await Task.Delay(180);
                suggestion = GeminiAiFallback.GenerateOfflineDemoPreset(prompt);
                if (!forceOffline && !_aiService.IsApiKeyConfigured)
                {
                    _notifications.ShowInfo("Hızlı Önizleme", "API anahtarı bulunamadığı için yerel profil önerisi oluşturuldu.");
                }
            }
            else
            {
                suggestion = await _aiService.GenerateVoicePresetAsync(prompt);
            }

            DisplayPresetSuggestion(suggestion);
        }
        catch (AiServiceUnavailableException ex)
        {
            _notifications.ShowWarning("API Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Preset Üretme Hatası", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
        }
    }

    private void DisplayPresetSuggestion(AiPresetSuggestionDto suggestion)
    {
        _currentPresetSuggestion = suggestion;
        _presetNameLabel.Text = suggestion.PresetName;
        _presetDescLabel.Text = suggestion.Description;

        _dspRows[0].SetValue(suggestion.PitchShiftSemitones);
        _dspRows[1].SetValue(suggestion.GateThresholdDb);
        _dspRows[2].SetValue(suggestion.EqLowGainDb);
        _dspRows[3].SetValue(suggestion.EqMidGainDb);
        _dspRows[4].SetValue(suggestion.EqHighGainDb);
        _dspRows[5].SetValue(suggestion.LimiterThresholdDb);

        _btnApplySavePreset.Enabled = true;
    }

    private async Task ApplyAndSavePresetAsync()
    {
        if (_currentPresetSuggestion is null)
        {
            return;
        }

        try
        {
            var entity = _currentPresetSuggestion.ToEntity();
            var saved = await _presetService.CreateAsync(entity);
            _audioEngine.ApplyVoicePreset(saved);
            PresetApplied?.Invoke(this, saved);
            _notifications.ShowSuccess("Profil Uygulandı", $"'{saved.PresetName}' aktif edildi ve kaydedildi.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Preset Kaydedilemedi", ex.Message);
        }
    }

    private async Task RunSemanticSearchAsync(bool forceOffline)
    {
        var query = _searchPromptEdit.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(query))
        {
            _notifications.ShowWarning("Arama Metni Gerekli", "Lütfen aramak istediğiniz sesin ruh halini veya kullanımını yazın.");
            return;
        }

        if (_tracks.Count == 0)
        {
            await RefreshDataAsync();
        }

        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);

            IReadOnlyList<AiSearchResultDto> results;
            if (forceOffline || !_aiService.IsApiKeyConfigured)
            {
                await Task.Delay(150);
                results = GeminiAiFallback.SearchOfflineSemantic(query, _tracks);
                if (!forceOffline && !_aiService.IsApiKeyConfigured)
                {
                    _notifications.ShowInfo("Çevrimdışı Arama", "API anahtarı olmadığı için çevrimdışı anlamsal arama kullanıldı.");
                }
            }
            else
            {
                results = await _aiService.SearchSoundSemanticAsync(query, _tracks);
            }

            var rows = results.Select(SearchResultRow.FromDto).ToList();
            _searchResultsGrid.DataSource = rows;
            _searchResultsView.RefreshData();
            UpdateSelectedMatchCard();

            if (rows.Count == 0)
            {
                _notifications.ShowInfo("Sonuç Bulunamadı", "Kütüphanede eşleşen bir ses bulunamadı.");
            }
        }
        catch (AiServiceUnavailableException ex)
        {
            _notifications.ShowWarning("Arama Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Arama Hatası", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
        }
    }

    private void UpdateSelectedMatchCard()
    {
        if (_searchResultsView.GetFocusedRow() is not SearchResultRow row)
        {
            _selectedMatch = null;
            _matchTitleLabel.Text = StudioLocalizationManager.T("ai.search.empty_title");
            _matchReasonLabel.Text = StudioLocalizationManager.T("ai.search.empty_reason");
            _matchConfidencePill.Text = "—";
            _btnPlayMatched.Enabled = false;
            return;
        }

        _selectedMatch = row.Dto;
        _matchTitleLabel.Text = row.TrackTitle;
        _matchReasonLabel.Text = row.MatchReason;
        _matchConfidencePill.Text = row.ConfidenceText;
        _btnPlayMatched.Enabled = true;
    }

    private async Task PlaySelectedMatchAsync()
    {
        if (_selectedMatch is null)
        {
            return;
        }

        var track = _tracks.FirstOrDefault(t => t.Id == _selectedMatch.AudioTrackId);
        if (track is null)
        {
            _notifications.ShowWarning("Ses Bulunamadı", "Seçili ses kaydı kütüphanede bulunamadı.");
            return;
        }

        try
        {
            await _audioEngine.PreviewFileAsync(track.FilePath, track.DefaultVolume);
            await _trackService.IncrementPlayCountAsync(track.Id);
            _notifications.ShowSuccess("Çalınıyor", $"'{track.Title}' ön dinleniyor.");
        }
        catch (Exception ex)
        {
            _notifications.ShowWarning("Oynatma Hatası", ex.Message);
        }
    }

    private async Task SuggestTagsAsync(bool forceOffline)
    {
        if (_tracks.Count == 0)
        {
            await RefreshDataAsync();
        }

        var selectedTracks = GetSelectedTagTracks();
        if (selectedTracks.Count == 0)
        {
            _notifications.ShowWarning("Ses Seçin", "Etiket önermek için soldaki listeden en az bir ses seçin.");
            return;
        }

        var categoryNames = _categories.Select(c => c.Name).ToList();
        var useOffline = forceOffline || !_aiService.IsApiKeyConfigured;
        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);

            if (!forceOffline && !_aiService.IsApiKeyConfigured)
            {
                _notifications.ShowInfo("Hızlı Öneri", "API anahtarı bulunamadığı için yerel etiket önerisi oluşturuldu.");
            }

            var results = new TagSuggestionRow[selectedTracks.Count];
            var fallbackCount = 0;

            if (useOffline)
            {
                await Task.Delay(120);
                for (var i = 0; i < selectedTracks.Count; i++)
                {
                    var track = selectedTracks[i];
                    var suggestion = GeminiAiFallback.SuggestOfflineTags(track.Title, categoryNames);
                    results[i] = new TagSuggestionRow
                    {
                        Track = track,
                        Suggestion = suggestion,
                        Rationale = string.IsNullOrWhiteSpace(suggestion.Rationale)
                            ? "Hızlı öneri hazır."
                            : suggestion.Rationale
                    };
                }
            }
            else
            {
                using var semaphore = new SemaphoreSlim(3, 3);
                var tasks = selectedTracks.Select(async (track, index) =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        var suggestion = await _aiService.SuggestTagsAsync(track.Title, categoryNames);
                        results[index] = new TagSuggestionRow
                        {
                            Track = track,
                            Suggestion = suggestion,
                            Rationale = string.IsNullOrWhiteSpace(suggestion.Rationale)
                                ? "Öneri hazır."
                                : suggestion.Rationale
                        };
                    }
                    catch (AiServiceUnavailableException)
                    {
                        Interlocked.Increment(ref fallbackCount);
                        var fallback = GeminiAiFallback.SuggestOfflineTags(track.Title, categoryNames);
                        results[index] = new TagSuggestionRow
                        {
                            Track = track,
                            Suggestion = fallback,
                            Rationale = "Bağlantı hatası nedeniyle hızlı öneri uygulandı."
                        };
                    }
                    catch (Exception)
                    {
                        Interlocked.Increment(ref fallbackCount);
                        var fallback = GeminiAiFallback.SuggestOfflineTags(track.Title, categoryNames);
                        results[index] = new TagSuggestionRow
                        {
                            Track = track,
                            Suggestion = fallback,
                            Rationale = "Öneri alınamadığı için hızlı öneri kullanıldı."
                        };
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);
            }

            _tagSuggestionRows = new(results.ToList());
            _tagResultsGrid.DataSource = _tagSuggestionRows;
            _tagResultsView.RefreshData();
            _tagResultsView.SelectAll();
            UpdateTagResultActionState();

            if (fallbackCount > 0)
            {
                _notifications.ShowWarning(
                    "Kısmi Bağlantı Sorunu",
                    $"{fallbackCount} ses için bağlantı hatası oluştu; hızlı öneri ile tamamlandı.");
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Etiket Öneri Hatası", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
        }
    }

    private bool CommitTagEditor()
    {
        _tagResultsView.CloseEditor();
        return _tagResultsView.UpdateCurrentRow();
    }

    private void EditFocusedSuggestion(bool remove)
    {
        if (!CommitTagEditor() || _tagResultsView.GetFocusedRow() is not TagSuggestionRow row) return;
        if (remove)
        {
            _tagSuggestionRows.Remove(row);
        }
        else
        {
            row.FormattedTags = string.Empty;
            _tagResultsView.RefreshRow(_tagResultsView.FocusedRowHandle);
        }
        UpdateTagResultActionState();
    }

    private async Task ApplySuggestedTagsToTrackAsync()
    {
        if (_tagSuggestionRows.Count == 0)
        {
            _notifications.ShowWarning("Öneri Yok", "Uygulamak için önce etiket önerisi oluşturun.");
            return;
        }

        if (!CommitTagEditor()) return;
        var rowsToApply = GetCheckedTagSuggestionRows();
        if (rowsToApply.Count == 0)
        {
            _notifications.ShowWarning("Öneri Seçin", "Uygulamak için en az bir öneri seçin.");
            return;
        }

        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);

            var appliedCount = 0;
            AudioTrack? lastUpdated = null;

            foreach (var row in rowsToApply)
            {
                var track = _tracks.FirstOrDefault(t => t.Id == row.Track.Id) ?? row.Track;
                var suggestion = row.Suggestion;
                if (suggestion is null)
                {
                    continue;
                }

                var matchedCategory = _categories.FirstOrDefault(c =>
                    c.Name.Equals(suggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase) ||
                    c.Name.Contains(suggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase));

                var updated = new AudioTrack
                {
                    Id = track.Id,
                    CreatedAt = track.CreatedAt,
                    Title = track.Title,
                    FilePath = track.FilePath,
                    DurationSeconds = track.DurationSeconds,
                    FileSizeKb = track.FileSizeKb,
                    Format = track.Format,
                    CategoryId = matchedCategory?.Id ?? track.CategoryId,
                    Tags = suggestion.FormattedTags,
                    PlayCount = track.PlayCount,
                    DefaultVolume = track.DefaultVolume
                };

                await _trackService.UpdateAsync(updated);
                row.Rationale = "Uygulandı";
                lastUpdated = updated;
                appliedCount++;
            }

            if (appliedCount > 0)
            {
                await RefreshDataAsync();
                _tagResultsView.RefreshData();
                _tagResultStatusLabel.Text = $"{appliedCount} ses güncellendi.";

                if (lastUpdated is not null)
                {
                    TrackGenerated?.Invoke(this, lastUpdated);
                }

                _notifications.ShowSuccess(
                    "Etiketler Uygulandı",
                    $"{appliedCount} sesin kategori ve etiketleri güncellendi.");
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Güncelleme Hatası", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
        }
    }

    private HashSet<int> GetCheckedTagTrackIds()
    {
        var ids = new HashSet<int>();
        if (_tagTracksView is null)
        {
            return ids;
        }

        foreach (var handle in _tagTracksView.GetSelectedRows())
        {
            if (handle >= 0 && _tagTracksView.GetRow(handle) is TagTrackRow row)
            {
                ids.Add(row.Track.Id);
            }
        }

        return ids;
    }

    private List<AudioTrack> GetSelectedTagTracks()
    {
        var tracks = new List<AudioTrack>();
        if (_tagTracksView is null)
        {
            return tracks;
        }

        foreach (var handle in _tagTracksView.GetSelectedRows())
        {
            if (handle >= 0 && _tagTracksView.GetRow(handle) is TagTrackRow row)
            {
                tracks.Add(row.Track);
            }
        }

        if (tracks.Count == 0 && _tagTracksView.GetFocusedRow() is TagTrackRow focusedRow)
        {
            tracks.Add(focusedRow.Track);
        }

        return tracks;
    }

    private List<TagSuggestionRow> GetCheckedTagSuggestionRows()
    {
        var rows = new List<TagSuggestionRow>();
        if (_tagResultsView is null)
        {
            return rows;
        }

        foreach (var handle in _tagResultsView.GetSelectedRows())
        {
            if (handle >= 0 && _tagResultsView.GetRow(handle) is TagSuggestionRow row && row.Suggestion is not null)
            {
                rows.Add(row);
            }
        }

        return rows;
    }

    private void UpdateTagSelectionCount()
    {
        if (_tagTracksView is null || _tagSelectionCountLabel is null)
        {
            return;
        }

        var checkedCount = _tagTracksView.GetSelectedRows().Count(h => h >= 0);
        if (checkedCount > 0)
        {
            _tagSelectionCountLabel.Text = $"{checkedCount} ses seçili";
        }
        else if (_tagTracksView.GetFocusedRow() is TagTrackRow)
        {
            _tagSelectionCountLabel.Text = "1 ses odaklı";
        }
        else
        {
            _tagSelectionCountLabel.Text = "0 ses seçili";
        }
    }

    private void UpdateTagResultActionState()
    {
        if (_tagResultsView is null || _btnApplyTagsToTrack is null || _tagResultStatusLabel is null)
        {
            return;
        }

        _removeSuggestion.Enabled = _clearTags.Enabled = _tagResultsView.IsDataRow(_tagResultsView.FocusedRowHandle);
        var total = _tagSuggestionRows.Count;
        var checkedCount = _tagResultsView.GetSelectedRows().Count(h => h >= 0);

        if (total == 0)
        {
            _tagResultStatusLabel.Text = "Soldan ses seçip öneri oluşturun.";
            _btnApplyTagsToTrack.Text = "Seçilenlere Uygula";
            _btnApplyTagsToTrack.Enabled = false;
            return;
        }

        _tagResultStatusLabel.Text = $"{total} ses için öneri hazır";
        _btnApplyTagsToTrack.Enabled = checkedCount > 0;
        _btnApplyTagsToTrack.Text = checkedCount == total
            ? "Tümünü Uygula"
            : $"Seçilenlere Uygula ({checkedCount})";
    }

    private string GetSelectedVoiceName()
    {
        var selected = _voiceGenVoiceCombo.Text?.Trim();
        if (string.IsNullOrWhiteSpace(selected))
        {
            return "Puck";
        }

        var spaceIdx = selected.IndexOf(' ');
        return spaceIdx > 0 ? selected[..spaceIdx].Trim() : selected;
    }

    private async Task GenerateVoiceClipAsync()
    {
        var prompt = _voiceGenPromptEdit.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(prompt))
        {
            _notifications.ShowWarning("Metin Gerekli", "Lütfen seslendirilmesini istediğiniz metni yazın.");
            return;
        }

        if (!_aiService.IsApiKeyConfigured)
        {
            _notifications.ShowWarning(
                "API Anahtarı Gerekli",
                "Ses üretimi için geçerli bir API anahtarı yapılandırılmalıdır.");
            return;
        }

        var voiceName = GetSelectedVoiceName();
        var outputDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MicBridgeStudio",
            "Generated");

        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);
            var generated = await _aiService.GenerateVoiceClipAsync(prompt, voiceName, outputDir);

            _currentVoiceClip = generated;
            _savedVoiceTrack = null;
            _voiceGenTitleEdit.Text = generated.Title;
            _voiceGenTitleEdit.Enabled = true;
            _voiceGenSummaryLabel.Text =
                $"Süre: {generated.DurationSeconds:0.0} sn   ·   Boyut: {generated.FileSizeKb:0.0} KB\n" +
                $"Ses Karakteri: {generated.VoiceName}\n\n" +
                "Klibi ön dinleyebilir, kütüphaneye kaydedebilir veya doğrudan bir Soundboard slotuna atayabilirsiniz.";

            _btnPreviewVoiceClip.Enabled = true;
            _btnSaveVoiceClip.Enabled = true;
            _btnSaveAndAssignVoiceClip.Enabled = true;

            _notifications.ShowSuccess("Ses Klibi Hazır", $"'{generated.Title}' başarıyla üretildi.");
        }
        catch (AiServiceUnavailableException ex)
        {
            _notifications.ShowWarning("Ses Üretim Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Ses Üretilemedi", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
        }
    }

    private async Task PreviewGeneratedVoiceClipAsync()
    {
        if (_currentVoiceClip is null || !File.Exists(_currentVoiceClip.FilePath))
        {
            _notifications.ShowWarning("Dosya Bulunamadı", "Ön dinleme için önce bir ses klibi üretin.");
            return;
        }

        try
        {
            await _audioEngine.PreviewFileAsync(_currentVoiceClip.FilePath, 1.0f);
        }
        catch (Exception ex)
        {
            _notifications.ShowWarning("Ön Dinleme Hatası", ex.Message);
        }
    }

    private async Task SaveGeneratedVoiceClipAsync(bool assignToSlot)
    {
        if (_currentVoiceClip is null || !File.Exists(_currentVoiceClip.FilePath))
        {
            _notifications.ShowWarning("Klip Bulunamadı", "Kaydetmek için önce bir ses klibi üretin.");
            return;
        }

        try
        {
            if (_savedVoiceTrack is null)
            {
                if (_categories.Count == 0)
                {
                    await RefreshDataAsync();
                }

                var title = _voiceGenTitleEdit.Text?.Trim();
                if (string.IsNullOrWhiteSpace(title))
                {
                    title = _currentVoiceClip.Title;
                }

                var defaultCategory = _categories.FirstOrDefault(c =>
                        c.Name.Contains("Efekt", StringComparison.OrdinalIgnoreCase) ||
                        c.Name.Contains("Ses", StringComparison.OrdinalIgnoreCase))
                    ?? _categories.FirstOrDefault();

                var newTrack = new AudioTrack
                {
                    Title = title,
                    FilePath = _currentVoiceClip.FilePath,
                    DurationSeconds = _currentVoiceClip.DurationSeconds,
                    FileSizeKb = _currentVoiceClip.FileSizeKb,
                    Format = "WAV",
                    CategoryId = defaultCategory?.Id ?? 1,
                    Tags = "ai, tts, seslendirme",
                    DefaultVolume = 1.0f
                };

                _savedVoiceTrack = await _trackService.CreateAsync(newTrack, validateFileExists: true);
                await RefreshDataAsync();
                TrackGenerated?.Invoke(this, _savedVoiceTrack);

                if (!assignToSlot)
                {
                    _notifications.ShowSuccess("Kütüphaneye Kaydedildi", $"'{_savedVoiceTrack.Title}' ses kütüphanesine eklendi.");
                }
            }
            else if (!assignToSlot)
            {
                _notifications.ShowInfo("Zaten Kaydedildi", $"'{_savedVoiceTrack.Title}' zaten kütüphanede mevcut.");
            }

            if (assignToSlot && _savedVoiceTrack is not null)
            {
                TrackAssignRequested?.Invoke(this, _savedVoiceTrack);
            }
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Kaydetme Hatası", ex.Message);
        }
    }


    private void SwitchAiTab(int index)
    {
        if (index < 0 || index >= _tabControl.TabPages.Count)
        {
            return;
        }

        _activeAiTabIndex = index;
        _tabControl.SelectedTabPageIndex = index;
        StyleAiTabButtons();
    }

    private void StyleAiTabButtons()
    {
        if (_btnTabTags is null || _btnTabVoiceGen is null)
        {
            return;
        }

        StudioThemeManager.StyleButton(
            _btnTabTags,
            _palette,
            isPrimary: _activeAiTabIndex == 0,
            cornerRadiusLogicalPx: StudioShapeTokens.PillCornerRadiusPx);
        StudioThemeManager.StyleButton(
            _btnTabVoiceGen,
            _palette,
            isPrimary: _activeAiTabIndex == 1,
            cornerRadiusLogicalPx: StudioShapeTokens.PillCornerRadiusPx);
    }

    public void ApplyLanguage()
    {
        _headerTitle.Text = StudioLocalizationManager.T("ai.title");
        _btnTabTags.Text = StudioLocalizationManager.EscapeMnemonic(StudioLocalizationManager.T("ai.tab.tags"));
        _btnTabTags.Width = Math.Max(150, TextRenderer.MeasureText(_btnTabTags.Text, _btnTabTags.Appearance.Font).Width + 32);
        _btnTabVoiceGen.Text = "Ses Üretici";
        _btnTabVoiceGen.Width = Math.Max(120, TextRenderer.MeasureText(_btnTabVoiceGen.Text, _btnTabVoiceGen.Appearance.Font).Width + 32);

        _tabPreset.Text = StudioLocalizationManager.TM("ai.tab.preset");
        _tabSearch.Text = StudioLocalizationManager.TM("ai.tab.search");
        _tabTags.Text = StudioLocalizationManager.TM("ai.tab.tags");

        // Tab 1: Preset Generator
        _presetPromptLabel.Text = StudioLocalizationManager.T("ai.preset.prompt_label");
        _presetPromptEdit.Properties.NullValuePrompt = StudioLocalizationManager.T("ai.preset.prompt_placeholder");
        _presetExamplesLabel.Text = StudioLocalizationManager.T("ai.preset.examples_label");
        foreach (var chip in _chipButtons)
        {
            if (chip.Tag is string key)
            {
                var text = StudioLocalizationManager.T(key);
                chip.Text = StudioLocalizationManager.EscapeMnemonic(text);
                chip.Width = Math.Max(140, TextRenderer.MeasureText(text, chip.Appearance.Font).Width + 28);
            }
        }

        _btnGeneratePreset.Text = StudioLocalizationManager.TM("ai.preset.btn_generate");
        _btnOfflinePreset.Text = StudioLocalizationManager.TM("ai.preset.btn_offline");
        _btnApplySavePreset.Text = StudioLocalizationManager.TM("ai.preset.btn_apply_save");

        if (_currentPresetSuggestion is null)
        {
            _presetNameLabel.Text = StudioLocalizationManager.T("ai.preset.empty_name");
            _presetDescLabel.Text = StudioLocalizationManager.T("ai.preset.empty_desc");
        }

        var metricKeys = new[]
        {
            "ai.metric.pitch",
            "ai.metric.gate",
            "ai.metric.eq_low",
            "ai.metric.eq_mid",
            "ai.metric.eq_high",
            "ai.metric.limiter"
        };
        for (var i = 0; i < Math.Min(_dspRows.Count, metricKeys.Length); i++)
        {
            _dspRows[i].SetLabel(StudioLocalizationManager.T(metricKeys[i]));
        }

        // Tab 2: Semantic Search
        _searchPromptLabel.Text = StudioLocalizationManager.T("ai.search.prompt_label");
        _searchPromptEdit.Properties.NullValuePrompt = StudioLocalizationManager.T("ai.search.prompt_placeholder");
        _btnSemanticSearch.Text = StudioLocalizationManager.TM("ai.search.btn_search");
        _btnOfflineSearch.Text = StudioLocalizationManager.TM("ai.search.btn_offline");
        _colSearchConfidence.Caption = StudioLocalizationManager.T("ai.search.col_confidence");
        _colSearchTrack.Caption = StudioLocalizationManager.T("ai.search.col_track");
        _colSearchReason.Caption = StudioLocalizationManager.T("ai.search.col_reason");
        _colSearchSlot.Caption = StudioLocalizationManager.T("ai.search.col_slot");
        _btnPlayMatched.Text = StudioLocalizationManager.TM("ai.search.btn_play");
        if (_selectedMatch is null)
        {
            _matchTitleLabel.Text = StudioLocalizationManager.T("ai.search.empty_title");
            _matchReasonLabel.Text = StudioLocalizationManager.T("ai.search.empty_reason");
        }

        // Tab 3: Batch Auto Tags
        _tagSelectLabel.Text = "Kütüphaneden Ses Seçin (1 veya daha fazla)";
        _btnTagSelectAll.Text = "Tümünü Seç";
        _btnTagClearSelection.Text = "Temizle";
        _colTagTitle.Caption = "Başlık";
        _colTagCategory.Caption = "Kategori";
        _colTagExisting.Caption = "Mevcut Etiketler";
        _btnSuggestTags.Text = StudioLocalizationManager.TM("ai.tags.btn_suggest");
        _btnGenerateVoiceClip.Text = StudioLocalizationManager.TM("ai.voice.generate");
        _removeSuggestion.Text = StudioLocalizationManager.TM("ai.tags.remove_row");
        _clearTags.Text = StudioLocalizationManager.TM("ai.tags.clear");
        _btnOfflineTags.Text = "Hızlı Öner";
        _tagResultHeaderLabel.Text = "Önerilen Kategori ve Etiketler";
        _colTagResTrack.Caption = "Ses";
        _colTagResCategory.Caption = "Önerilen Kategori";
        _colTagResTags.Caption = "Önerilen Etiketler";
        _colTagResRationale.Caption = "Durum / Gerekçe";
        UpdateTagSelectionCount();
        UpdateTagResultActionState();
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        StudioThemeManager.StylePanelCard(_headerPanel, _palette);
        _headerTitle.Appearance.ForeColor = _palette.Text;
        _headerTitle.Appearance.Options.UseForeColor = true;

        StudioThemeManager.StyleTabControl(_tabControl, _palette);
        StyleAiTabButtons();

        StudioThemeManager.StylePanelCard(_presetInputCard, _palette);
        StudioThemeManager.StylePanelCard(_presetResultCard, _palette);
        StudioThemeManager.StylePanelCard(_searchTopCard, _palette);
        StudioThemeManager.StylePanelCard(_searchMatchCard, _palette);
        StudioThemeManager.StylePanelCard(_tagInputCard, _palette);
        StudioThemeManager.StylePanelCard(_tagResultCard, _palette);
        StudioThemeManager.StylePanelCard(_voiceGenInputCard, _palette);
        StudioThemeManager.StylePanelCard(_voiceGenResultCard, _palette);

        StudioThemeManager.StyleEditor(_presetPromptEdit, _palette);
        StudioThemeManager.StyleEditor(_searchPromptEdit, _palette);
        StudioThemeManager.StyleEditor(_voiceGenPromptEdit, _palette);
        StudioThemeManager.StyleEditor(_voiceGenVoiceCombo, _palette);
        StudioThemeManager.StyleEditor(_voiceGenTitleEdit, _palette);

        StudioThemeManager.StyleGridView(_searchResultsView, _palette);
        StudioThemeManager.StyleGridView(_tagTracksView, _palette);
        StudioThemeManager.StyleGridView(_tagResultsView, _palette);

        StudioThemeManager.StyleButton(_btnGeneratePreset, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflinePreset, _palette);
        StudioThemeManager.StyleButton(_btnApplySavePreset, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnSemanticSearch, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflineSearch, _palette);
        StudioThemeManager.StyleButton(_btnPlayMatched, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_removeSuggestion, _palette);
        StudioThemeManager.StyleButton(_clearTags, _palette);
        StudioThemeManager.StyleButton(_btnTagSelectAll, _palette);
        StudioThemeManager.StyleButton(_btnTagClearSelection, _palette);
        StudioThemeManager.StyleButton(_btnSuggestTags, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflineTags, _palette);
        StudioThemeManager.StyleButton(_btnApplyTagsToTrack, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnGenerateVoiceClip, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnPreviewVoiceClip, _palette);
        StudioThemeManager.StyleButton(_btnSaveVoiceClip, _palette);
        StudioThemeManager.StyleButton(_btnSaveAndAssignVoiceClip, _palette, isPrimary: true);

        var primaryIconColor = StudioPaletteTokens.RelativeLuminance(_palette.Accent) > 0.55
            ? Color.FromArgb(16, 16, 20)
            : Color.White;
        _btnGeneratePreset.ImageOptions.SvgImage = StudioSvgIcons.Get("sparkle", primaryIconColor);
        _btnSemanticSearch.ImageOptions.SvgImage = StudioSvgIcons.Get("search", primaryIconColor);
        _btnPlayMatched.ImageOptions.SvgImage = StudioSvgIcons.Get("play", primaryIconColor);
        _btnSuggestTags.ImageOptions.SvgImage = StudioSvgIcons.Get("ai", primaryIconColor);
        _btnGenerateVoiceClip.ImageOptions.SvgImage = StudioSvgIcons.Get("sparkle", primaryIconColor);
        _btnPreviewVoiceClip.ImageOptions.SvgImage = StudioSvgIcons.Get("play", _palette.Text);

        foreach (var chip in _chipButtons)
        {
            StudioThemeManager.StyleButton(chip, _palette);
        }

        foreach (var chip in _voiceGenChipButtons)
        {
            StudioThemeManager.StyleButton(chip, _palette);
        }

        _presetNameLabel.Appearance.ForeColor = _palette.Text;
        _presetNameLabel.Appearance.Options.UseForeColor = true;
        _presetDescLabel.Appearance.ForeColor = _palette.Secondary;
        _presetDescLabel.Appearance.Options.UseForeColor = true;

        _matchTitleLabel.Appearance.ForeColor = _palette.Text;
        _matchTitleLabel.Appearance.Options.UseForeColor = true;
        _matchReasonLabel.Appearance.ForeColor = _palette.Secondary;
        _matchReasonLabel.Appearance.Options.UseForeColor = true;
        _matchConfidencePill.Appearance.ForeColor = _palette.Accent;
        _matchConfidencePill.Appearance.Options.UseForeColor = true;

        _tagSelectLabel.Appearance.ForeColor = _palette.Text;
        _tagSelectLabel.Appearance.Options.UseForeColor = true;
        _tagSelectionCountLabel.Appearance.ForeColor = _palette.Accent;
        _tagSelectionCountLabel.Appearance.Options.UseForeColor = true;
        _tagResultHeaderLabel.Appearance.ForeColor = _palette.Text;
        _tagResultHeaderLabel.Appearance.Options.UseForeColor = true;
        _tagResultStatusLabel.Appearance.ForeColor = _palette.Secondary;
        _tagResultStatusLabel.Appearance.Options.UseForeColor = true;

        _voiceGenPromptLabel.Appearance.ForeColor = _palette.Text;
        _voiceGenPromptLabel.Appearance.Options.UseForeColor = true;
        _voiceGenVoiceLabel.Appearance.ForeColor = _palette.Secondary;
        _voiceGenVoiceLabel.Appearance.Options.UseForeColor = true;
        _voiceGenExamplesLabel.Appearance.ForeColor = _palette.Secondary;
        _voiceGenExamplesLabel.Appearance.Options.UseForeColor = true;
        _voiceGenResultHeaderLabel.Appearance.ForeColor = _palette.Text;
        _voiceGenResultHeaderLabel.Appearance.Options.UseForeColor = true;
        _voiceGenTitleLabel.Appearance.ForeColor = _palette.Secondary;
        _voiceGenTitleLabel.Appearance.Options.UseForeColor = true;
        _voiceGenSummaryLabel.Appearance.ForeColor = _palette.Secondary;
        _voiceGenSummaryLabel.Appearance.Options.UseForeColor = true;

        foreach (var row in _dspRows)
        {
            row.ApplyTheme(_palette);
        }
    }

    private static LabelControl CreateSectionLabel(string text)
    {
        return new LabelControl
        {
            Text = text,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                TextOptions = { HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };
    }

    private static LabelControl CreateMutedLabel(string text)
    {
        return new LabelControl
        {
            Text = text,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { Font = new Font("Segoe UI", 8.5f) }
        };
    }

    private sealed class DspMetricRow
    {
        private readonly LabelControl _label;
        private readonly ProgressBarControl _bar;
        private readonly LabelControl _valueLabel;
        private readonly float _min;
        private readonly float _max;
        private readonly string _unit;

        public DspMetricRow(LabelControl label, ProgressBarControl bar, LabelControl valueLabel, float min, float max, string unit)
        {
            _label = label;
            _bar = bar;
            _valueLabel = valueLabel;
            _min = min;
            _max = max;
            _unit = unit;
        }

        public void SetLabel(string text)
        {
            _label.Text = text;
        }

        public void SetValue(float value)
        {
            var clamped = Math.Clamp(value, _min, _max);
            var percent = (int)Math.Round(((clamped - _min) / (_max - _min)) * 100f);
            _bar.EditValue = Math.Clamp(percent, 0, 100);
            _valueLabel.Text = $"{clamped:+0.0;-0.0;0.0} {_unit}";
        }

        public void ApplyTheme(StudioPalette palette)
        {
            _label.Appearance.ForeColor = palette.Secondary;
            _label.Appearance.Options.UseForeColor = true;
            _valueLabel.Appearance.ForeColor = palette.Accent;
            _valueLabel.Appearance.Options.UseForeColor = true;

            _bar.LookAndFeel.UseDefaultLookAndFeel = false;
            _bar.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
            _bar.Properties.StartColor = palette.Accent;
            _bar.Properties.EndColor = palette.Accent;
            _bar.Properties.Appearance.BackColor = palette.Surface2;
            _bar.Properties.Appearance.BorderColor = palette.Border;
            _bar.Properties.Appearance.Options.UseBackColor = true;
            _bar.Properties.Appearance.Options.UseBorderColor = true;
        }
    }

    private sealed class SearchResultRow
    {
        public AiSearchResultDto Dto { get; init; } = null!;
        public string ConfidenceText => $"{Math.Round(Dto.ConfidenceScore * 100):0}%";
        public string TrackTitle => Dto.TrackTitle;
        public string MatchReason => Dto.MatchReason;
        public string SlotText => Dto.AssignedSlotNumber.HasValue ? $"Slot #{Dto.AssignedSlotNumber}" : "—";

        public static SearchResultRow FromDto(AiSearchResultDto dto) => new() { Dto = dto };
    }

    private sealed class TagTrackRow
    {
        public AudioTrack Track { get; init; } = null!;
        public string Title => Track.Title;
        public string CategoryName { get; init; } = "—";
        public string Tags => string.IsNullOrWhiteSpace(Track.Tags) ? "—" : Track.Tags;
    }

    private sealed class TagSuggestionRow
    {
        public AudioTrack Track { get; init; } = null!;
        public AiTagSuggestionDto? Suggestion { get; set; }
        public string TrackTitle => Track.Title;
        public string SuggestedCategory => Suggestion?.SuggestedCategory ?? "—";
        public string FormattedTags
        {
            get => Suggestion?.FormattedTags ?? string.Empty;
            set
            {
                if (Suggestion is null) return;
                var tags = (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                Suggestion = Suggestion with { Tags = tags };
            }
        }
        public string Rationale { get; set; } = string.Empty;
    }
}
