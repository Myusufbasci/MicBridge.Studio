using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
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
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Google Gemini AI Studio workspace featuring all 3 required AI scenarios:
/// (1) Natural-language Voice DSP Preset generator with live parameter preview & save/apply,
/// (2) Semantic Soundboard Search with confidence scores & one-click playback,
/// (3) Automatic Category & Tag suggester persisting directly to SQLite.
/// </summary>
public class AiStudioControl : XtraUserControl, IStudioThemeAware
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
    private LabelControl _apiStatusPill = null!;
    private XtraTabControl _tabControl = null!;

    // Tab 1: Voice Preset Generator
    private PanelControl _presetInputCard = null!;
    private PanelControl _presetResultCard = null!;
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
    private TextEdit _searchPromptEdit = null!;
    private SimpleButton _btnSemanticSearch = null!;
    private SimpleButton _btnOfflineSearch = null!;
    private GridControl _searchResultsGrid = null!;
    private GridView _searchResultsView = null!;
    private LabelControl _matchTitleLabel = null!;
    private LabelControl _matchReasonLabel = null!;
    private LabelControl _matchConfidencePill = null!;
    private SimpleButton _btnPlayMatched = null!;
    private AiSearchResultDto? _selectedMatch;

    // Tab 3: Auto Tag & Category Suggester
    private PanelControl _tagInputCard = null!;
    private PanelControl _tagResultCard = null!;
    private SearchLookUpEdit _tagTrackLookup = null!;
    private TextEdit _tagManualInput = null!;
    private SimpleButton _btnSuggestTags = null!;
    private SimpleButton _btnOfflineTags = null!;
    private LabelControl _tagCategoryBadge = null!;
    private LabelControl _tagPillsLabel = null!;
    private LabelControl _tagRationaleLabel = null!;
    private SimpleButton _btnApplyTagsToTrack = null!;
    private AiTagSuggestionDto? _currentTagSuggestion;

    public event EventHandler<VoicePreset>? PresetApplied;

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
        ApplyTheme(StudioThemeManager.CurrentPalette);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);

        // Header card with API key status pill
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(14, 10, 14, 10)
        };

        _headerTitle = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 340,
            Text = "Google Gemini AI Ses Stüdyosu",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold),
                TextOptions = { VAlignment = VertAlignment.Center }
            }
        };

        _apiStatusPill = new LabelControl
        {
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 310,
            Text = _aiService.IsApiKeyConfigured
                ? "●  Gemini API Bağlı"
                : "●  API Anahtarı Yok — Çevrimdışı Demo Destekli",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center }
            }
        };

        _headerPanel.Controls.Add(_apiStatusPill);
        _headerPanel.Controls.Add(_headerTitle);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

        // 3-Tab AI Workspace
        _tabControl = new XtraTabControl
        {
            Dock = DockStyle.Fill
        };
        _tabControl.AppearancePage.Header.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        _tabControl.AppearancePage.Header.Options.UseFont = true;

        var tabPreset = new XtraTabPage { Text = "1. Ses Efekti Üretici (DSP Preset)" };
        BuildPresetGeneratorTab(tabPreset);

        var tabSearch = new XtraTabPage { Text = "2. Akıllı Ses Arama (Semantic)" };
        BuildSemanticSearchTab(tabSearch);

        var tabTags = new XtraTabPage { Text = "3. Otomatik Kategori && Etiket" };
        BuildAutoTagTab(tabTags);

        _tabControl.TabPages.AddRange(new[] { tabPreset, tabSearch, tabTags });

        Controls.Add(_tabControl);
        Controls.Add(spacer);
        Controls.Add(_headerPanel);
    }

    private void BuildPresetGeneratorTab(XtraTabPage page)
    {
        page.Padding = new Padding(12);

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
        _presetInputCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(16) };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        leftLayout.Controls.Add(CreateSectionLabel("Nasıl bir ses tonu istiyorsunuz?"), 0, 0);

        _presetPromptEdit = new MemoEdit { Dock = DockStyle.Fill };
        _presetPromptEdit.Properties.NullValuePrompt = "Örn: Sıcak gece radyo spikeri, hafif bas vurgulu ve temiz gürültü kapısı...";
        leftLayout.Controls.Add(_presetPromptEdit, 0, 1);

        leftLayout.Controls.Add(CreateMutedLabel("Hızlı Örnek İstemler:"), 0, 2);

        var chipsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };
        var suggestions = new[]
        {
            "Askeri telsiz pilotu",
            "Gece radyo spikeri",
            "Derin robotik ses",
            "Sıcak podcast"
        };
        foreach (var text in suggestions)
        {
            var chip = new SimpleButton
            {
                Text = text,
                AutoWidthInLayoutControl = true,
                Width = 150,
                Height = 30,
                Margin = new Padding(0, 0, 8, 8)
            };
            chip.Click += (_, _) => _presetPromptEdit.Text = text;
            _chipButtons.Add(chip);
            chipsFlow.Controls.Add(chip);
        }
        leftLayout.Controls.Add(chipsFlow, 0, 3);

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            BackColor = Color.Transparent
        };

        _btnGeneratePreset = new SimpleButton { Text = "Gemini ile Preset Üret", Width = 190, Height = 38, Margin = new Padding(0, 0, 10, 0) };
        _btnGeneratePreset.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnGeneratePreset.Click += async (_, _) => await GeneratePresetAsync(forceOffline: false);

        _btnOfflinePreset = new SimpleButton { Text = "Çevrimdışı Demo Önizle", Width = 175, Height = 38 };
        _btnOfflinePreset.Click += async (_, _) => await GeneratePresetAsync(forceOffline: true);

        actionsFlow.Controls.Add(_btnGeneratePreset);
        actionsFlow.Controls.Add(_btnOfflinePreset);

        var bottomHolder = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        bottomHolder.Controls.Add(actionsFlow);
        leftLayout.Controls.Add(bottomHolder, 0, 4);

        _presetInputCard.Controls.Add(leftLayout);
        grid.Controls.Add(_presetInputCard, 0, 0);

        // Right: Live DSP parameter visualization & Apply/Save
        _presetResultCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(16), Margin = new Padding(12, 0, 0, 0) };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        _presetNameLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Henüz bir preset üretilmedi",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 12f, FontStyle.Bold)
            }
        };
        rightLayout.Controls.Add(_presetNameLabel, 0, 0);

        _presetDescLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Soldan bir istem girip Gemini AI veya Çevrimdışı Demo ile DSP parametrelerini önizleyin.",
            Appearance =
            {
                Font = new Font("Segoe UI", 9f),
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
            Padding = new Padding(0, 6, 0, 6)
        };
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        metricsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));

        var metricSpecs = new (string Label, float Min, float Max, string Unit)[]
        {
            ("Pitch Shift", -12f, 12f, "st"),
            ("Noise Gate", -90f, 0f, "dB"),
            ("EQ Low (Bas)", -18f, 18f, "dB"),
            ("EQ Mid (Orta)", -18f, 18f, "dB"),
            ("EQ High (Tiz)", -18f, 18f, "dB"),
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
                    Font = new Font("Segoe UI Semibold", 9f),
                    TextOptions = { VAlignment = VertAlignment.Center }
                }
            };

            var bar = new ProgressBarControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 8, 6, 8)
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
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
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
            Width = 220,
            Height = 38,
            Enabled = false
        };
        _btnApplySavePreset.Click += async (_, _) => await ApplyAndSavePresetAsync();

        var applyRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
        applyRow.Controls.Add(_btnApplySavePreset);
        rightLayout.Controls.Add(applyRow, 0, 3);

        _presetResultCard.Controls.Add(rightLayout);
        grid.Controls.Add(_presetResultCard, 1, 0);

        page.Controls.Add(grid);
    }

    private void BuildSemanticSearchTab(XtraTabPage page)
    {
        page.Padding = new Padding(12);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));

        // Top search bar card
        _searchTopCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(14) };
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

        var searchLbl = CreateSectionLabel("Aradığınız duygu veya sahneyi doğal dille yazın:");
        searchLayout.Controls.Add(searchLbl, 0, 0);
        searchLayout.SetColumnSpan(searchLbl, 3);

        _searchPromptEdit = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 0) };
        _searchPromptEdit.Properties.NullValuePrompt = "Örn: Yarış kazandığımda çalacak coşkulu bir şey...";
        _searchPromptEdit.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await RunSemanticSearchAsync(forceOffline: false);
            }
        };

        _btnSemanticSearch = new SimpleButton { Text = "Gemini ile Ara", Dock = DockStyle.Fill, Margin = new Padding(0, 3, 8, 0) };
        _btnSemanticSearch.Click += async (_, _) => await RunSemanticSearchAsync(forceOffline: false);

        _btnOfflineSearch = new SimpleButton { Text = "Çevrimdışı Ara", Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 0) };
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

        _searchResultsView.Columns.Add(new GridColumn { FieldName = nameof(SearchResultRow.ConfidenceText), Caption = "Uyum %", Visible = true, VisibleIndex = 0, Width = 80 });
        _searchResultsView.Columns.Add(new GridColumn { FieldName = nameof(SearchResultRow.TrackTitle), Caption = "Eşleşen Ses", Visible = true, VisibleIndex = 1, Width = 220 });
        _searchResultsView.Columns.Add(new GridColumn { FieldName = nameof(SearchResultRow.MatchReason), Caption = "Yapay Zeka Gerekçesi", Visible = true, VisibleIndex = 2, Width = 360 });
        _searchResultsView.Columns.Add(new GridColumn { FieldName = nameof(SearchResultRow.SlotText), Caption = "Slot", Visible = true, VisibleIndex = 3, Width = 72 });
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
        page.Padding = new Padding(12);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        // Left: Track selector / manual input
        _tagInputCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(16) };
        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        leftLayout.Controls.Add(CreateSectionLabel("Kütüphaneden Ses Seçin"), 0, 0);

        _tagTrackLookup = new SearchLookUpEdit { Dock = DockStyle.Top, Height = 32 };
        _tagTrackLookup.Properties.DisplayMember = nameof(AudioTrack.Title);
        _tagTrackLookup.Properties.ValueMember = nameof(AudioTrack.Id);
        _tagTrackLookup.Properties.NullText = "Bir ses kaydı seçin...";
        _tagTrackLookup.Properties.View.Columns.Clear();
        _tagTrackLookup.Properties.View.Columns.Add(new GridColumn { FieldName = nameof(AudioTrack.Title), Caption = "Başlık", Visible = true, VisibleIndex = 0, Width = 200 });
        _tagTrackLookup.Properties.View.Columns.Add(new GridColumn { FieldName = nameof(AudioTrack.Tags), Caption = "Mevcut Etiketler", Visible = true, VisibleIndex = 1, Width = 180 });
        _tagTrackLookup.EditValueChanged += (_, _) =>
        {
            if (GetSelectedTagTrack() is { } track)
            {
                _tagManualInput.Text = track.Title;
            }
        };
        leftLayout.Controls.Add(_tagTrackLookup, 0, 1);

        leftLayout.Controls.Add(CreateMutedLabel("Veya Dosya Adı / Başlık Yazın:"), 0, 2);

        _tagManualInput = new TextEdit { Dock = DockStyle.Top, Height = 32 };
        _tagManualInput.Properties.NullValuePrompt = "Örn: victory_fanfare_applause.wav";
        leftLayout.Controls.Add(_tagManualInput, 0, 3);

        var tagBtnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            BackColor = Color.Transparent
        };

        _btnSuggestTags = new SimpleButton { Text = "Gemini Etiket Öner", Width = 175, Height = 38, Margin = new Padding(0, 0, 10, 0) };
        _btnSuggestTags.Click += async (_, _) => await SuggestTagsAsync(forceOffline: false);

        _btnOfflineTags = new SimpleButton { Text = "Çevrimdışı Öner", Width = 145, Height = 38 };
        _btnOfflineTags.Click += async (_, _) => await SuggestTagsAsync(forceOffline: true);

        tagBtnFlow.Controls.Add(_btnSuggestTags);
        tagBtnFlow.Controls.Add(_btnOfflineTags);

        var tagBtnHolder = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        tagBtnHolder.Controls.Add(tagBtnFlow);
        leftLayout.Controls.Add(tagBtnHolder, 0, 4);

        _tagInputCard.Controls.Add(leftLayout);
        grid.Controls.Add(_tagInputCard, 0, 0);

        // Right: Suggested category + tags + Apply button
        _tagResultCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(16), Margin = new Padding(12, 0, 0, 0) };
        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        rightLayout.Controls.Add(CreateSectionLabel("Önerilen Kategori & Etiketler"), 0, 0);

        _tagCategoryBadge = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Kategori: —",
            Appearance = { Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold) }
        };
        rightLayout.Controls.Add(_tagCategoryBadge, 0, 1);

        _tagPillsLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "#etiketler burada görünecek",
            Appearance =
            {
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                TextOptions = { WordWrap = WordWrap.Wrap }
            }
        };
        rightLayout.Controls.Add(_tagPillsLabel, 0, 2);

        _tagRationaleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Bir ses seçip öneri ürettikten sonra tek tıkla SQLite veritabanına uygulayabilirsiniz.",
            Appearance =
            {
                Font = new Font("Segoe UI", 9f),
                TextOptions = { WordWrap = WordWrap.Wrap }
            }
        };
        rightLayout.Controls.Add(_tagRationaleLabel, 0, 3);

        _btnApplyTagsToTrack = new SimpleButton
        {
            Text = "Seçili Sese Uygula",
            Dock = DockStyle.Right,
            Width = 185,
            Height = 38,
            Enabled = false
        };
        _btnApplyTagsToTrack.Click += async (_, _) => await ApplySuggestedTagsToTrackAsync();

        var applyHolder = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
        applyHolder.Controls.Add(_btnApplyTagsToTrack);
        rightLayout.Controls.Add(applyHolder, 0, 4);

        _tagResultCard.Controls.Add(rightLayout);
        grid.Controls.Add(_tagResultCard, 1, 0);

        page.Controls.Add(grid);
    }

    public async Task RefreshDataAsync()
    {
        try
        {
            _tracks = await _trackService.GetAllAsync();
            _categories = await _categoryService.GetAllAsync();
            _tagTrackLookup.Properties.DataSource = _tracks;
            UpdateApiStatusPill();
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
                    _notifications.ShowInfo("Çevrimdışı Demo Modu", "Gemini API anahtarı tanımlı olmadığı için çevrimdışı demo preset üretildi.");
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
            _notifications.ShowWarning("Gemini API Hatası", ex.Message);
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
            _notifications.ShowSuccess("Preset Uygulandı & Kaydedildi", $"'{saved.PresetName}' aktif edildi ve SQLite veritabanına kaydedildi.");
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
                    _notifications.ShowInfo("Çevrimdışı Arama", "Gemini API anahtarı olmadığı için çevrimdışı anlamsal arama kullanıldı.");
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
            _notifications.ShowWarning("Gemini Arama Hatası", ex.Message);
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
            _matchTitleLabel.Text = "Eşleşen ses seçilmedi";
            _matchReasonLabel.Text = "Arama sonuçlarından bir satıra tıklayın.";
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
        var input = _tagManualInput.Text?.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            input = GetSelectedTagTrack()?.Title;
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            _notifications.ShowWarning("Ses Seçin", "Etiket önermek için bir ses seçin veya başlık yazın.");
            return;
        }

        var categoryNames = _categories.Select(c => c.Name).ToList();
        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            overlay = SplashScreenManager.ShowOverlayForm(this);

            AiTagSuggestionDto suggestion;
            if (forceOffline || !_aiService.IsApiKeyConfigured)
            {
                await Task.Delay(150);
                suggestion = GeminiAiFallback.SuggestOfflineTags(input, categoryNames);
            }
            else
            {
                suggestion = await _aiService.SuggestTagsAsync(input, categoryNames);
            }

            _currentTagSuggestion = suggestion;
            _tagCategoryBadge.Text = $"Önerilen Kategori: {suggestion.SuggestedCategory}";
            _tagPillsLabel.Text = suggestion.Tags.Count > 0
                ? string.Join("   ", suggestion.Tags.Select(t => t.StartsWith('#') ? t : $"#{t}"))
                : "—";
            _tagRationaleLabel.Text = string.IsNullOrWhiteSpace(suggestion.Rationale)
                ? "Etiketler başarıyla oluşturuldu."
                : suggestion.Rationale;
            _btnApplyTagsToTrack.Enabled = GetSelectedTagTrack() is not null;
        }
        catch (AiServiceUnavailableException ex)
        {
            _notifications.ShowWarning("Gemini Etiket Hatası", ex.Message);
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

    private async Task ApplySuggestedTagsToTrackAsync()
    {
        var track = GetSelectedTagTrack();
        if (track is null || _currentTagSuggestion is null)
        {
            _notifications.ShowWarning("Ses Seçin", "Öneriyi kaydetmek için soldan bir kütüphane sesi seçin.");
            return;
        }

        try
        {
            var matchedCategory = _categories.FirstOrDefault(c =>
                c.Name.Equals(_currentTagSuggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains(_currentTagSuggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase));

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
                Tags = _currentTagSuggestion.FormattedTags,
                PlayCount = track.PlayCount,
                DefaultVolume = track.DefaultVolume
            };

            await _trackService.UpdateAsync(updated);
            await RefreshDataAsync();
            _notifications.ShowSuccess("Etiketler Uygulandı", $"'{track.Title}' güncellendi.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Güncelleme Hatası", ex.Message);
        }
    }

    private AudioTrack? GetSelectedTagTrack()
    {
        return _tagTrackLookup.EditValue is int id
            ? _tracks.FirstOrDefault(t => t.Id == id)
            : null;
    }

    private void UpdateApiStatusPill()
    {
        var configured = _aiService.IsApiKeyConfigured;
        _apiStatusPill.Text = configured
            ? "●  Gemini API Bağlı"
            : "●  API Anahtarı Yok — Çevrimdışı Demo Destekli";

        var tone = configured ? _palette.Accent : _palette.Amber;
        var pillBg = StudioPaletteTokens.Blend(tone, _palette.Surface2, 0.22);
        var pillFg = StudioPaletteTokens.EnsureReadableAccent(tone, _palette.Surface2, 4.0);
        var pillBorder = StudioPaletteTokens.Blend(tone, _palette.Border, 0.35);
        StudioThemeManager.StylePillLabel(
            _apiStatusPill,
            pillBg,
            pillFg,
            pillBorder,
            StudioShapeTokens.PillCornerRadiusPx);
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        StudioThemeManager.StylePanelCard(_headerPanel, _palette);
        _headerTitle.Appearance.ForeColor = _palette.Text;
        _headerTitle.Appearance.Options.UseForeColor = true;
        UpdateApiStatusPill();

        StudioThemeManager.StyleTabControl(_tabControl, _palette);

        StudioThemeManager.StylePanelCard(_presetInputCard, _palette);
        StudioThemeManager.StylePanelCard(_presetResultCard, _palette);
        StudioThemeManager.StylePanelCard(_searchTopCard, _palette);
        StudioThemeManager.StylePanelCard(_searchMatchCard, _palette);
        StudioThemeManager.StylePanelCard(_tagInputCard, _palette);
        StudioThemeManager.StylePanelCard(_tagResultCard, _palette);

        StudioThemeManager.StyleEditor(_presetPromptEdit, _palette);
        StudioThemeManager.StyleEditor(_searchPromptEdit, _palette);
        StudioThemeManager.StyleEditor(_tagTrackLookup, _palette);
        StudioThemeManager.StyleEditor(_tagManualInput, _palette);

        StudioThemeManager.StyleGridView(_searchResultsView, _palette);
        StudioThemeManager.StyleGridView(_tagTrackLookup.Properties.View, _palette);

        StudioThemeManager.StyleButton(_btnGeneratePreset, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflinePreset, _palette);
        StudioThemeManager.StyleButton(_btnApplySavePreset, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnSemanticSearch, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflineSearch, _palette);
        StudioThemeManager.StyleButton(_btnPlayMatched, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnSuggestTags, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnOfflineTags, _palette);
        StudioThemeManager.StyleButton(_btnApplyTagsToTrack, _palette, isPrimary: true);

        var primaryIconColor = StudioPaletteTokens.RelativeLuminance(_palette.Accent) > 0.55
            ? Color.FromArgb(16, 16, 20)
            : Color.White;
        _btnGeneratePreset.ImageOptions.SvgImage = StudioSvgIcons.Get("sparkle", primaryIconColor);
        _btnSemanticSearch.ImageOptions.SvgImage = StudioSvgIcons.Get("search", primaryIconColor);
        _btnPlayMatched.ImageOptions.SvgImage = StudioSvgIcons.Get("play", primaryIconColor);
        _btnSuggestTags.ImageOptions.SvgImage = StudioSvgIcons.Get("ai", primaryIconColor);

        foreach (var chip in _chipButtons)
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

        _tagCategoryBadge.Appearance.ForeColor = _palette.Accent;
        _tagCategoryBadge.Appearance.Options.UseForeColor = true;
        _tagPillsLabel.Appearance.ForeColor = _palette.Text;
        _tagPillsLabel.Appearance.Options.UseForeColor = true;
        _tagRationaleLabel.Appearance.ForeColor = _palette.Secondary;
        _tagRationaleLabel.Appearance.Options.UseForeColor = true;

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
}
