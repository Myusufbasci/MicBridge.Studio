using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Localization;
using MicBridge.Core.Theme;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Dedicated Desktop Settings &amp; Appearance module achieving full parity with the Android
/// Settings -&gt; Appearance &amp; Language panel: 20-language live selector, System / Dark / Soft Cream
/// theme selection, 6 everyday preset accents, custom accent color picker + hex entry with
/// WCAG &gt;= 4.5:1 contrast protection, and one-click reset to shared defaults (Dark + Green #10B981).
/// </summary>
public sealed class SettingsPanelControl : XtraUserControl, IStudioThemeAware, IStudioLanguageAware
{
    private readonly Action<StudioThemeMode, string?> _applyAppearance;
    private readonly Action _resetAppearance;
    private readonly Action<string> _applyLanguage;
    private readonly INotificationService _notifications;
    private readonly string _settingsFilePath;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private bool _syncingUi;

    // Header
    private readonly PanelControl _headerPanel;
    private readonly LabelControl _titleLabel;
    private readonly LabelControl _subtitleLabel;
    private readonly SimpleButton _resetAllButton;

    // Scrollable body
    private readonly XtraScrollableControl _scrollHost;
    private readonly PanelControl _scrollContainer;

    // Cards
    private readonly PanelControl _languageCard;
    private readonly PanelControl _themeCard;
    private readonly PanelControl _accentCard;
    private readonly PanelControl _summaryCard;
    private readonly LabelControl _languageCardHeader;
    private readonly LabelControl _themeCardHeader;
    private readonly LabelControl _accentCardHeader;
    private readonly LabelControl _summaryCardHeader;
    private readonly List<Panel> _surfacePanels = new();
    private readonly List<Panel> _gapPanels = new();
    private readonly List<LabelControl> _sectionHeaders = new();
    private readonly List<LabelControl> _fieldLabels = new();

    // Language selector controls (20-language catalog)
    private readonly LabelControl _languageActiveValueLabel;
    private readonly LabelControl _languageFieldLabel;
    private readonly LookUpEdit _languageLookup;
    private readonly LabelControl _languageHintLabel;

    // Theme mode controls (exact 3 Android choices: System, Dark, Light/WarmCream)
    private readonly SimpleButton _btnSystemMode;
    private readonly SimpleButton _btnDarkMode;
    private readonly SimpleButton _btnCreamMode;
    private readonly LabelControl _themeActiveValueLabel;

    // Accent controls (6 Android presets + custom accent + default reset)
    private readonly LabelControl _accentActiveValueLabel;
    private readonly LabelControl _customAccentFieldLabel;
    private readonly List<(SimpleButton Button, AccentPreset Preset)> _presetButtons = new();
    private readonly ColorPickEdit _customColorPick;
    private readonly TextEdit _customHexEdit;
    private readonly SimpleButton _applyHexButton;
    private readonly SimpleButton _defaultGreenButton;

    // Live contrast & persistence summary labels
    private readonly LabelControl _summaryThemeCaptionLabel;
    private readonly LabelControl _summaryAccentCaptionLabel;
    private readonly LabelControl _summaryLanguageCaptionLabel;
    private readonly LabelControl _summaryContrastCaptionLabel;
    private readonly LabelControl _summaryPersistenceCaptionLabel;
    private readonly LabelControl _summaryThemeLabel;
    private readonly LabelControl _summaryAccentLabel;
    private readonly LabelControl _summaryLanguageLabel;
    private readonly LabelControl _summaryContrastLabel;
    private readonly LabelControl _summaryPersistenceLabel;

    public SettingsPanelControl(
        Action<StudioThemeMode, string?> applyAppearance,
        Action resetAppearance,
        INotificationService notifications,
        string? settingsFilePath = null,
        Action<string>? applyLanguage = null)
    {
        _applyAppearance = applyAppearance ?? throw new ArgumentNullException(nameof(applyAppearance));
        _resetAppearance = resetAppearance ?? throw new ArgumentNullException(nameof(resetAppearance));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _applyLanguage = applyLanguage ?? StudioLocalizationManager.ApplyLanguage;
        _settingsFilePath = string.IsNullOrWhiteSpace(settingsFilePath)
            ? StudioUserPreferences.GetDefaultFilePath()
            : settingsFilePath;

        Dock = DockStyle.Fill;
        Padding = new Padding(0);

        // 1. Header bar
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 68,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(18, 12, 18, 10)
        };

        var headerRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        _titleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _titleLabel.Appearance.Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold);
        _titleLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _titleLabel.Appearance.Options.UseFont = true;
        _titleLabel.Appearance.Options.UseTextOptions = true;

        _subtitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _subtitleLabel.Appearance.Font = new Font("Segoe UI", 8.75f);
        _subtitleLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _subtitleLabel.Appearance.Options.UseFont = true;
        _subtitleLabel.Appearance.Options.UseTextOptions = true;

        titleStack.Controls.Add(_titleLabel, 0, 0);
        titleStack.Controls.Add(_subtitleLabel, 0, 1);

        _resetAllButton = new SimpleButton
        {
            Width = 172,
            Height = 34,
            Margin = new Padding(12, 4, 0, 0),
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                SvgImageSize = new Size(15, 15)
            }
        };
        _resetAllButton.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _resetAllButton.Appearance.Options.UseFont = true;
        _resetAllButton.Click += (_, _) => _resetAppearance();

        headerRow.Controls.Add(titleStack, 0, 0);
        headerRow.Controls.Add(_resetAllButton, 1, 0);
        _headerPanel.Controls.Add(headerRow);

        // 2. Scroll host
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
            Padding = new Padding(18, 12, 18, 18)
        };
        _scrollHost.Controls.Add(_scrollContainer);

        // Build cards (Dock.Top stacks bottom-to-top)
        _summaryCard = CreateCard(string.Empty, null, out _summaryCardHeader, out var summaryBody);
        _accentCard = CreateCard(string.Empty, out _accentCardHeader, out _accentActiveValueLabel, out var accentBody);
        _themeCard = CreateCard(string.Empty, out _themeCardHeader, out _themeActiveValueLabel, out var themeBody);
        _languageCard = CreateCard(string.Empty, out _languageCardHeader, out _languageActiveValueLabel, out var languageBody);

        // --- Card 0: Language Selector (20-Language Catalog) ---
        var languageRow = CreateSurfacePanel(34, new Padding(0, 2, 0, 2));
        var languageLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        languageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168));
        languageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        languageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _languageFieldLabel = CreateFieldLabel(string.Empty);
        _languageFieldLabel.Dock = DockStyle.Fill;

        _languageLookup = new LookUpEdit
        {
            Dock = DockStyle.Left,
            Width = 280,
            Height = 28,
            Margin = new Padding(0, 2, 0, 2)
        };
        _languageLookup.Properties.DataSource = StudioLanguages.All;
        _languageLookup.Properties.DisplayMember = nameof(StudioLanguage.NativeName);
        _languageLookup.Properties.ValueMember = nameof(StudioLanguage.Code);
        _languageLookup.Properties.Columns.Clear();
        _languageLookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(StudioLanguage.NativeName)));
        _languageLookup.Properties.ShowHeader = false;
        _languageLookup.Properties.ShowFooter = false;
        _languageLookup.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _languageLookup.Properties.SearchMode = SearchMode.AutoFilter;
        _languageLookup.Properties.DropDownRows = 10;
        _languageLookup.Properties.Appearance.Font = new Font("Segoe UI Semibold", 9f);
        _languageLookup.Properties.Appearance.Options.UseFont = true;
        _languageLookup.EditValueChanged += OnLanguageSelectionChanged;

        var lookupWrap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        lookupWrap.Controls.Add(_languageLookup);
        _surfacePanels.Add(lookupWrap);

        languageLayout.Controls.Add(_languageFieldLabel, 0, 0);
        languageLayout.Controls.Add(lookupWrap, 1, 0);
        languageRow.Controls.Add(languageLayout);

        var languageHintRow = CreateSurfacePanel(22, new Padding(0, 2, 0, 0));
        _languageHintLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _languageHintLabel.Appearance.Font = new Font("Segoe UI", 8.25f);
        _languageHintLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        _languageHintLabel.Appearance.Options.UseFont = true;
        _languageHintLabel.Appearance.Options.UseTextOptions = true;
        languageHintRow.Controls.Add(_languageHintLabel);

        // Add bottom-to-top for Dock.Top
        languageBody.Controls.Add(languageHintRow);
        languageBody.Controls.Add(languageRow);

        // --- Card 1: Theme Mode (System / Obsidian Dark / Soft Cream) ---
        var themeGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 76,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        themeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        _surfacePanels.Add(themeGrid);

        _btnSystemMode = CreateThemeOptionButton(string.Empty, new Padding(0, 0, 8, 0));
        _btnSystemMode.Click += (_, _) => _applyAppearance(StudioThemeMode.System, StudioThemeManager.CurrentAccentHex);

        _btnDarkMode = CreateThemeOptionButton(string.Empty, new Padding(4, 0, 4, 0));
        _btnDarkMode.Click += (_, _) => _applyAppearance(StudioThemeMode.Dark, StudioThemeManager.CurrentAccentHex);

        _btnCreamMode = CreateThemeOptionButton(string.Empty, new Padding(8, 0, 0, 0));
        _btnCreamMode.Click += (_, _) => _applyAppearance(StudioThemeMode.WarmCream, StudioThemeManager.CurrentAccentHex);

        themeGrid.Controls.Add(_btnSystemMode, 0, 0);
        themeGrid.Controls.Add(_btnDarkMode, 1, 0);
        themeGrid.Controls.Add(_btnCreamMode, 2, 0);
        themeBody.Controls.Add(themeGrid);

        // --- Card 2: Accent Colour (6 Android presets + Custom Color + Reset Green) ---
        var customPanel = CreateSurfacePanel(42, new Padding(0, 8, 0, 0));
        var customLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        customLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        customLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144));
        customLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        customLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        customLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        customLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _customAccentFieldLabel = CreateFieldLabel(string.Empty);
        _customAccentFieldLabel.Dock = DockStyle.Fill;

        _customColorPick = new ColorPickEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 8, 2)
        };
        _customColorPick.Properties.ShowWebColors = false;
        _customColorPick.Properties.ShowSystemColors = false;
        _customColorPick.Properties.ShowCustomColors = true;
        _customColorPick.Properties.StoreColorAsInteger = false;
        _customColorPick.EditValueChanged += OnCustomColorPicked;

        _customHexEdit = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 8, 2)
        };
        _customHexEdit.Properties.MaxLength = 9;
        _customHexEdit.Properties.NullValuePrompt = "#10B981";
        _customHexEdit.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyCustomHexFromInput();
            }
        };

        _applyHexButton = new SimpleButton
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 8, 2)
        };
        _applyHexButton.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        _applyHexButton.Appearance.Options.UseFont = true;
        _applyHexButton.Click += (_, _) => ApplyCustomHexFromInput();

        var greenResetWrap = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _defaultGreenButton = new SimpleButton
        {
            Dock = DockStyle.Left,
            Width = 148,
            Height = 30
        };
        _defaultGreenButton.Appearance.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        _defaultGreenButton.Appearance.Options.UseFont = true;
        _defaultGreenButton.Click += (_, _) => _applyAppearance(StudioThemeManager.CurrentMode, StudioPaletteTokens.DefaultAccentHex);
        greenResetWrap.Controls.Add(_defaultGreenButton);
        _surfacePanels.Add(greenResetWrap);

        customLayout.Controls.Add(_customAccentFieldLabel, 0, 0);
        customLayout.Controls.Add(_customColorPick, 1, 0);
        customLayout.Controls.Add(_customHexEdit, 2, 0);
        customLayout.Controls.Add(_applyHexButton, 3, 0);
        customLayout.Controls.Add(greenResetWrap, 4, 0);
        customPanel.Controls.Add(customLayout);

        // 3x2 Preset Chips Grid (exact match to Android StudioLayout.kt PRESET_ACCENTS.chunked(3))
        var presetGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 112,
            ColumnCount = 3,
            RowCount = 2,
            Padding = new Padding(0, 4, 0, 4),
            Margin = new Padding(0)
        };
        presetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        presetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        presetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        presetGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        presetGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        _surfacePanels.Add(presetGrid);

        for (var i = 0; i < StudioPaletteTokens.PresetAccents.Count; i++)
        {
            var preset = StudioPaletteTokens.PresetAccents[i];
            var presetCopy = preset;
            var col = i % 3;
            var row = i / 3;

            var btn = new SimpleButton
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(col > 0 ? 4 : 0, row > 0 ? 6 : 0, col < 2 ? 4 : 0, 0),
                ImageOptions =
                {
                    ImageToTextAlignment = ImageAlignToText.LeftCenter,
                    SvgImageSize = new Size(20, 20)
                }
            };
            btn.Appearance.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
            btn.Appearance.Options.UseFont = true;
            btn.Click += (_, _) => _applyAppearance(StudioThemeManager.CurrentMode, presetCopy.Hex);

            _presetButtons.Add((btn, presetCopy));
            presetGrid.Controls.Add(btn, col, row);
        }

        // Add bottom-to-top for Dock.Top
        accentBody.Controls.Add(customPanel);
        accentBody.Controls.Add(presetGrid);

        // --- Card 3: Summary & Persistence ---
        _summaryThemeLabel = CreateSummaryRow(summaryBody, out _summaryThemeCaptionLabel);
        _summaryAccentLabel = CreateSummaryRow(summaryBody, out _summaryAccentCaptionLabel);
        _summaryLanguageLabel = CreateSummaryRow(summaryBody, out _summaryLanguageCaptionLabel);
        _summaryContrastLabel = CreateSummaryRow(summaryBody, out _summaryContrastCaptionLabel);
        _summaryPersistenceLabel = CreateSummaryRow(summaryBody, out _summaryPersistenceCaptionLabel);

        // Stack cards top-to-bottom (reverse order for Dock.Top)
        _scrollContainer.Controls.Add(_summaryCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_accentCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_themeCard);
        _scrollContainer.Controls.Add(CreateCardGap());
        _scrollContainer.Controls.Add(_languageCard);

        Controls.Add(_scrollHost);
        Controls.Add(_headerPanel);

        ApplyLanguage();
        ApplyTheme(_palette);
    }

    public void ApplyLanguage()
    {
        _syncingUi = true;
        try
        {
            _titleLabel.Text = StudioLocalizationManager.T("settings.title");
            _subtitleLabel.Text = StudioLocalizationManager.T("settings.subtitle");
            _resetAllButton.Text = StudioLocalizationManager.TM("common.reset_defaults");

            _languageCardHeader.Text = StudioLocalizationManager.T("settings.section.language");
            _languageFieldLabel.Text = StudioLocalizationManager.T("settings.language.label");
            _languageHintLabel.Text = StudioLocalizationManager.T("settings.language.hint");
            _languageActiveValueLabel.Text = $"{StudioLocalizationManager.CurrentLanguage.NativeName} ({StudioLocalizationManager.CurrentCode})";
            _languageLookup.EditValue = StudioLocalizationManager.CurrentCode;

            _themeCardHeader.Text = StudioLocalizationManager.T("settings.section.theme");
            _accentCardHeader.Text = StudioLocalizationManager.T("settings.section.accent");
            _customAccentFieldLabel.Text = StudioLocalizationManager.T("settings.accent.custom_label");
            _applyHexButton.Text = StudioLocalizationManager.TM("common.apply");
            _defaultGreenButton.Text = StudioLocalizationManager.TM("accent.default_green");

            _summaryCardHeader.Text = StudioLocalizationManager.T("settings.section.summary");
            _summaryThemeCaptionLabel.Text = StudioLocalizationManager.T("settings.summary.active_theme");
            _summaryAccentCaptionLabel.Text = StudioLocalizationManager.T("settings.summary.accent");
            _summaryLanguageCaptionLabel.Text = StudioLocalizationManager.T("settings.summary.language");
            _summaryContrastCaptionLabel.Text = StudioLocalizationManager.T("settings.summary.contrast");
            _summaryPersistenceCaptionLabel.Text = StudioLocalizationManager.T("settings.summary.settings_file");

            SyncSelectionsFromThemeManager();
        }
        finally
        {
            _syncingUi = false;
        }
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;
        _syncingUi = true;
        try
        {
            BackColor = _palette.Background;
            ForeColor = _palette.Text;

            _headerPanel.Appearance.BackColor = _palette.Surface;
            _headerPanel.Appearance.BorderColor = _palette.Border;
            _headerPanel.Appearance.Options.UseBackColor = true;
            _headerPanel.Appearance.Options.UseBorderColor = true;

            _titleLabel.Appearance.ForeColor = _palette.Text;
            _titleLabel.Appearance.Options.UseForeColor = true;
            _subtitleLabel.Appearance.ForeColor = _palette.Secondary;
            _subtitleLabel.Appearance.Options.UseForeColor = true;

            StudioThemeManager.StyleButton(_resetAllButton, _palette);
            _resetAllButton.ImageOptions.SvgImage = StudioSvgIcons.Get("reset", _palette.Accent);

            _scrollHost.BackColor = _palette.Background;
            _scrollHost.ForeColor = _palette.Text;
            _scrollHost.Appearance.BackColor = _palette.Background;
            _scrollHost.Appearance.Options.UseBackColor = true;

            _scrollContainer.Appearance.BackColor = _palette.Background;
            _scrollContainer.Appearance.Options.UseBackColor = true;

            StudioThemeManager.StylePanelCard(_languageCard, _palette);
            StudioThemeManager.StylePanelCard(_themeCard, _palette);
            StudioThemeManager.StylePanelCard(_accentCard, _palette);
            StudioThemeManager.StylePanelCard(_summaryCard, _palette);

            foreach (var panel in _surfacePanels)
            {
                panel.BackColor = _palette.Surface;
            }

            foreach (var gap in _gapPanels)
            {
                gap.BackColor = _palette.Background;
            }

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

            _languageActiveValueLabel.Appearance.ForeColor = _palette.Accent;
            _languageActiveValueLabel.Appearance.Options.UseForeColor = true;
            _languageHintLabel.Appearance.ForeColor = _palette.Muted;
            _languageHintLabel.Appearance.Options.UseForeColor = true;

            _themeActiveValueLabel.Appearance.ForeColor = _palette.Accent;
            _themeActiveValueLabel.Appearance.Options.UseForeColor = true;
            _accentActiveValueLabel.Appearance.ForeColor = _palette.Accent;
            _accentActiveValueLabel.Appearance.Options.UseForeColor = true;

            StudioThemeManager.StyleEditor(_languageLookup, _palette);
            StudioThemeManager.StyleEditor(_customColorPick, _palette);
            StudioThemeManager.StyleEditor(_customHexEdit, _palette);
            StudioThemeManager.StyleButton(_applyHexButton, _palette, isPrimary: true);
            StudioThemeManager.StyleButton(_defaultGreenButton, _palette);

            SyncSelectionsFromThemeManager();
        }
        finally
        {
            _syncingUi = false;
        }
    }

    private void OnLanguageSelectionChanged(object? sender, EventArgs e)
    {
        if (_syncingUi || _languageLookup.EditValue is not string code || string.IsNullOrWhiteSpace(code))
        {
            return;
        }

        if (string.Equals(code, StudioLocalizationManager.CurrentCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _applyLanguage(code);
    }

    private void SyncSelectionsFromThemeManager()
    {
        var currentMode = StudioThemeManager.CurrentMode;
        var resolvedMode = StudioThemeManager.ResolvedMode;
        var rawAccentHex = StudioThemeManager.CurrentAccentHex;
        var systemDark = StudioThemeManager.IsSystemDarkMode();

        var darkName = StudioLocalizationManager.T("theme.dark");
        var creamName = StudioLocalizationManager.T("theme.cream");
        var systemName = StudioLocalizationManager.T("theme.system");
        var systemResolvedName = systemDark ? darkName : creamName;

        _btnSystemMode.Text = StudioLocalizationManager.EscapeMnemonic(
            $"{systemName}\n{StudioLocalizationManager.Format("theme.system_windows_subtitle", systemResolvedName)}");
        _btnDarkMode.Text = StudioLocalizationManager.EscapeMnemonic(
            $"{darkName}\n{StudioLocalizationManager.T("theme.dark_subtitle")}");
        _btnCreamMode.Text = StudioLocalizationManager.EscapeMnemonic(
            $"{creamName}\n{StudioLocalizationManager.T("theme.cream_subtitle")}");

        StyleOptionButton(_btnSystemMode, currentMode == StudioThemeMode.System, "system");
        StyleOptionButton(_btnDarkMode, currentMode == StudioThemeMode.Dark, "moon");
        StyleOptionButton(_btnCreamMode, currentMode == StudioThemeMode.WarmCream, "sun");

        _themeActiveValueLabel.Text = currentMode switch
        {
            StudioThemeMode.System => StudioLocalizationManager.Format("theme.system_resolved", systemResolvedName),
            StudioThemeMode.WarmCream => creamName,
            _ => darkName
        };

        var matchedPreset = StudioPaletteTokens.PresetFor(rawAccentHex);
        var accentLabel = matchedPreset is not null
            ? StudioLocalizationManager.AccentName(matchedPreset)
            : StudioLocalizationManager.T("common.custom");

        _accentActiveValueLabel.Text = matchedPreset is not null
            ? $"{accentLabel} ({matchedPreset.Hex})"
            : StudioLocalizationManager.Format("accent.custom_hex", rawAccentHex);

        foreach (var (button, preset) in _presetButtons)
        {
            button.Text = StudioLocalizationManager.EscapeMnemonic(
                $"{StudioLocalizationManager.AccentName(preset)}  ({preset.Hex})");

            var isSelected = matchedPreset is not null &&
                string.Equals(matchedPreset.Hex, preset.Hex, StringComparison.OrdinalIgnoreCase);

            StyleAccentChipButton(button, preset, isSelected);
        }

        _customColorPick.Color = StudioThemeManager.Hex(rawAccentHex);
        _customHexEdit.Text = rawAccentHex;

        var surfaceContrast = StudioPaletteTokens.ContrastRatio(_palette.Accent, _palette.Surface);
        var surface2Contrast = StudioPaletteTokens.ContrastRatio(_palette.Accent, _palette.Surface2);

        var resolvedThemeName = resolvedMode == StudioThemeMode.Dark ? darkName : creamName;
        _summaryThemeLabel.Text = currentMode == StudioThemeMode.System
            ? StudioLocalizationManager.Format("theme.system_arrow", resolvedThemeName)
            : resolvedThemeName;
        _summaryAccentLabel.Text = string.Equals(rawAccentHex, _palette.AccentHex, StringComparison.OrdinalIgnoreCase)
            ? $"{accentLabel} · {rawAccentHex}"
            : StudioLocalizationManager.Format("settings.summary.contrast_protected", accentLabel, rawAccentHex, _palette.AccentHex);
        _summaryLanguageLabel.Text = $"{StudioLocalizationManager.CurrentLanguage.NativeName}  ({StudioLocalizationManager.CurrentCode})";
        _summaryContrastLabel.Text = StudioLocalizationManager.Format(
            "settings.summary.contrast_value",
            surfaceContrast.ToString("F2", CultureInfo.InvariantCulture),
            surface2Contrast.ToString("F2", CultureInfo.InvariantCulture));
        _summaryPersistenceLabel.Text = _settingsFilePath;

        foreach (var lbl in new[] { _summaryThemeLabel, _summaryAccentLabel, _summaryLanguageLabel, _summaryContrastLabel, _summaryPersistenceLabel })
        {
            lbl.Appearance.ForeColor = _palette.Text;
            lbl.Appearance.Options.UseForeColor = true;
        }
    }

    private void StyleOptionButton(SimpleButton button, bool isSelected, string iconKey)
    {
        StudioThemeManager.StyleButton(
            button,
            _palette,
            cornerRadiusLogicalPx: StudioShapeTokens.ProminentButtonCornerRadiusPx);
        if (isSelected)
        {
            button.Appearance.BackColor = _palette.AccentSurfaceTint(0.18);
            button.Appearance.BorderColor = _palette.Accent;
            button.Appearance.ForeColor = _palette.Text;
            button.AppearanceHovered.BackColor = _palette.AccentSurfaceTint(0.24);
            button.AppearanceHovered.BorderColor = _palette.Accent;
            button.AppearancePressed.BackColor = _palette.AccentSurfaceTint(0.30);
            button.AppearancePressed.BorderColor = _palette.Accent;
            button.Invalidate();
        }

        button.ImageOptions.SvgImage = StudioSvgIcons.Get(iconKey, isSelected ? _palette.Accent : _palette.Secondary);
    }

    private void StyleAccentChipButton(SimpleButton button, AccentPreset preset, bool isSelected)
    {
        StudioThemeManager.StyleButton(
            button,
            _palette,
            cornerRadiusLogicalPx: StudioShapeTokens.ButtonCornerRadiusPx);
        if (isSelected)
        {
            button.Appearance.BackColor = _palette.AccentSurfaceTint(0.16);
            button.Appearance.BorderColor = _palette.Accent;
            button.Appearance.ForeColor = _palette.Text;
            button.AppearanceHovered.BackColor = _palette.AccentSurfaceTint(0.22);
            button.AppearanceHovered.BorderColor = _palette.Accent;
            button.AppearancePressed.BackColor = _palette.AccentSurfaceTint(0.28);
            button.AppearancePressed.BorderColor = _palette.Accent;
            button.Invalidate();
        }

        button.ImageOptions.SvgImage = StudioSvgIcons.GetAccentSwatch(
            StudioThemeManager.Hex(preset.Hex),
            isSelected,
            _palette);
    }

    private void OnCustomColorPicked(object? sender, EventArgs e)
    {
        if (_syncingUi)
        {
            return;
        }

        var chosen = _customColorPick.Color;
        if (chosen.IsEmpty)
        {
            return;
        }

        var hex = StudioPaletteTokens.ToHex(chosen);
        _applyAppearance(StudioThemeManager.CurrentMode, hex);
    }

    private void ApplyCustomHexFromInput()
    {
        var text = _customHexEdit.Text?.Trim();
        if (!StudioPaletteTokens.TryNormalizeOpaqueHex(text, out var normalized))
        {
            _notifications.ShowWarning(
                "Geçersiz Renk Kodu",
                "Lütfen #RRGGBB biçiminde geçerli bir renk kodu girin (ör. #10B981 veya #EC4899).");
            _customHexEdit.Text = StudioThemeManager.CurrentAccentHex;
            return;
        }

        _applyAppearance(StudioThemeManager.CurrentMode, normalized);
    }

    private SimpleButton CreateThemeOptionButton(string text, Padding margin)
    {
        var btn = new SimpleButton
        {
            Dock = DockStyle.Fill,
            Text = text,
            Margin = margin,
            ImageOptions =
            {
                ImageToTextAlignment = ImageAlignToText.LeftCenter,
                SvgImageSize = new Size(20, 20)
            }
        };
        btn.Appearance.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
        btn.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        btn.Appearance.Options.UseFont = true;
        return btn;
    }

    private PanelControl CreateCard(string title, out LabelControl headerLabel, out LabelControl valueLabel, out Panel body)
    {
        valueLabel = new LabelControl
        {
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        valueLabel.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        valueLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        valueLabel.Appearance.Options.UseFont = true;
        valueLabel.Appearance.Options.UseTextOptions = true;
        return CreateCard(title, valueLabel, out headerLabel, out body);
    }

    private PanelControl CreateCard(string title, LabelControl? rightValueLabel, out LabelControl headerLabel, out Panel body)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16, 12, 16, 14)
        };

        var headerRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 24,
            Padding = new Padding(0, 0, 0, 4)
        };
        _surfacePanels.Add(headerRow);

        headerLabel = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        headerLabel.Appearance.Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        headerLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        headerLabel.Appearance.Options.UseFont = true;
        headerLabel.Appearance.Options.UseTextOptions = true;
        _sectionHeaders.Add(headerLabel);
        headerRow.Controls.Add(headerLabel);

        if (rightValueLabel is not null)
        {
            headerRow.Controls.Add(rightValueLabel);
        }

        body = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0, 4, 0, 0)
        };
        _surfacePanels.Add(body);

        card.Controls.Add(body);
        card.Controls.Add(headerRow);
        return card;
    }

    private LabelControl CreateSummaryRow(Panel body, out LabelControl captionLabel)
    {
        var row = CreateSurfacePanel(24, new Padding(0, 2, 0, 2));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        captionLabel = CreateFieldLabel(string.Empty);
        captionLabel.Dock = DockStyle.Fill;

        var val = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        val.Appearance.Font = new Font("Segoe UI", 8.75f);
        val.Appearance.TextOptions.Trimming = Trimming.EllipsisPath;
        val.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        val.Appearance.Options.UseFont = true;
        val.Appearance.Options.UseTextOptions = true;

        layout.Controls.Add(captionLabel, 0, 0);
        layout.Controls.Add(val, 1, 0);
        row.Controls.Add(layout);

        // Add at index 0 so rows display top-to-bottom with Dock.Top
        body.Controls.Add(row);
        body.Controls.SetChildIndex(row, 0);
        return val;
    }

    private Panel CreateSurfacePanel(int height, Padding? padding = null)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = height,
            Padding = padding ?? new Padding(0)
        };
        _surfacePanels.Add(panel);
        return panel;
    }

    private Panel CreateCardGap()
    {
        var gap = new Panel
        {
            Dock = DockStyle.Top,
            Height = 12
        };
        _gapPanels.Add(gap);
        return gap;
    }

    private LabelControl CreateFieldLabel(string text)
    {
        var lbl = new LabelControl
        {
            Text = text,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lbl.Appearance.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        lbl.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        lbl.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;
        lbl.Appearance.Options.UseFont = true;
        lbl.Appearance.Options.UseTextOptions = true;
        _fieldLabels.Add(lbl);
        return lbl;
    }
}
