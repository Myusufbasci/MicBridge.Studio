using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Reports;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Analytics & Reporting dashboard featuring 4 KPI stat cards, two DevExpress ChartControl
/// visualizations (Top Played Bar Chart & Category Distribution Doughnut), recent ActivityLog
/// GridControl, and XtraReport preview / PDF export.
/// </summary>
public class AnalyticsDashboardControl : XtraUserControl, IStudioThemeAware
{
    private readonly IAudioTrackService _trackService;
    private readonly IActivityLogService _activityLogService;
    private readonly ISoundboardService _soundboardService;
    private readonly INotificationService _notifications;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private Dictionary<string, Color> _categoryColorMap = new(StringComparer.OrdinalIgnoreCase);

    // Header
    private PanelControl _headerPanel = null!;
    private LabelControl _headerTitle = null!;
    private SimpleButton _btnRefresh = null!;
    private SimpleButton _btnPreviewReport = null!;
    private SimpleButton _btnExportPdf = null!;

    // 4 KPI Cards
    private readonly List<KpiCardWidgets> _kpiCards = new();

    // Charts
    private PanelControl _barChartCard = null!;
    private PanelControl _doughnutChartCard = null!;
    private ChartControl _topTracksChart = null!;
    private ChartControl _categoryChart = null!;

    // Activity Log Grid
    private PanelControl _logCard = null!;
    private LabelControl _logHeading = null!;
    private GridControl _activityGrid = null!;
    private GridView _activityGridView = null!;

    public AnalyticsDashboardControl(
        IAudioTrackService trackService,
        IActivityLogService activityLogService,
        ISoundboardService soundboardService,
        INotificationService notifications)
    {
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _activityLogService = activityLogService ?? throw new ArgumentNullException(nameof(activityLogService));
        _soundboardService = soundboardService ?? throw new ArgumentNullException(nameof(soundboardService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        BuildLayout();
        ApplyTheme(StudioThemeManager.CurrentPalette);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));  // Header
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128)); // 4 KPI cards
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));   // 2 Charts
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));   // ActivityLog grid

        // Row 0: Header
        _headerPanel = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(14, 8, 14, 8) };
        _headerTitle = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 320,
            Text = "Stüdyo Analitik & Raporlama",
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold),
                TextOptions = { VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        var btnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent
        };

        _btnExportPdf = new SimpleButton { Text = "PDF Dışa Aktar", Width = 140, Height = 36, Margin = new Padding(8, 0, 0, 0) };
        _btnExportPdf.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnExportPdf.Click += async (_, _) => await ExportReportPdfAsync();

        _btnPreviewReport = new SimpleButton { Text = "Raporu Önizle (XtraReport)", Width = 205, Height = 36, Margin = new Padding(8, 0, 0, 0) };
        _btnPreviewReport.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnPreviewReport.Click += async (_, _) => await ShowReportPreviewAsync();

        _btnRefresh = new SimpleButton { Text = "Yenile", Width = 92, Height = 36, Margin = new Padding(0) };
        _btnRefresh.Click += async (_, _) => await RefreshDataAsync();

        btnFlow.Controls.Add(_btnExportPdf);
        btnFlow.Controls.Add(_btnPreviewReport);
        btnFlow.Controls.Add(_btnRefresh);

        _headerPanel.Controls.Add(btnFlow);
        _headerPanel.Controls.Add(_headerTitle);
        root.Controls.Add(_headerPanel, 0, 0);

        // Row 1: 4 KPI Stat Cards
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 10, 0, 10)
        };
        for (var i = 0; i < 4; i++)
        {
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        var kpiTitles = new[]
        {
            ("TOPLAM SES", "0", "Kütüphane envanteri"),
            ("DOLU SLOT", "0 / 12", "Stream Deck 4×3"),
            ("TOPLAM OYNATMA", "0", "Tüm zamanlar"),
            ("EN POPÜLER SES", "—", "En yüksek oynatma")
        };

        for (var i = 0; i < kpiTitles.Length; i++)
        {
            var card = CreateKpiCard(kpiTitles[i].Item1, kpiTitles[i].Item2, kpiTitles[i].Item3, i > 0 ? 10 : 0);
            _kpiCards.Add(card);
            kpiRow.Controls.Add(card.CardPanel, i, 0);
        }
        root.Controls.Add(kpiRow, 0, 1);

        // Row 2: Two ChartControls side by side
        var chartsRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 0, 0, 10)
        };
        chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        _barChartCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(8) };
        _topTracksChart = new ChartControl { Dock = DockStyle.Fill };
        _topTracksChart.Legend.Visibility = DefaultBoolean.False;
        _topTracksChart.BorderOptions.Visibility = DefaultBoolean.False;
        _barChartCard.Controls.Add(_topTracksChart);

        _doughnutChartCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(10, 0, 0, 0) };
        _categoryChart = new ChartControl { Dock = DockStyle.Fill };
        _categoryChart.BorderOptions.Visibility = DefaultBoolean.False;
        _categoryChart.CustomDrawSeriesPoint += OnCategoryChartCustomDrawSeriesPoint;
        _doughnutChartCard.Controls.Add(_categoryChart);

        chartsRow.Controls.Add(_barChartCard, 0, 0);
        chartsRow.Controls.Add(_doughnutChartCard, 1, 0);
        root.Controls.Add(chartsRow, 0, 2);

        // Row 3: Recent ActivityLog GridControl
        _logCard = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(10) };
        _logHeading = new LabelControl
        {
            Dock = DockStyle.Top,
            Height = 26,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Son Stüdyo Aktiviteleri (ActivityLog)",
            Appearance = { Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold) }
        };

        _activityGrid = new GridControl { Dock = DockStyle.Fill };
        _activityGridView = new GridView(_activityGrid);
        _activityGrid.MainView = _activityGridView;
        _activityGridView.OptionsBehavior.Editable = false;
        _activityGridView.OptionsView.ShowGroupPanel = false;
        _activityGridView.OptionsSelection.EnableAppearanceFocusedCell = false;

        _activityGridView.Columns.Add(new GridColumn { FieldName = nameof(ActivityLogRow.TimestampText), Caption = "Zaman", Visible = true, VisibleIndex = 0, Width = 140 });
        _activityGridView.Columns.Add(new GridColumn { FieldName = nameof(ActivityLogRow.ActionTypeText), Caption = "İşlem Türü", Visible = true, VisibleIndex = 1, Width = 130 });
        _activityGridView.Columns.Add(new GridColumn { FieldName = nameof(ActivityLogRow.Description), Caption = "Açıklama", Visible = true, VisibleIndex = 2, Width = 340 });
        _activityGridView.Columns.Add(new GridColumn { FieldName = nameof(ActivityLogRow.Details), Caption = "Ayrıntı", Visible = true, VisibleIndex = 3, Width = 220 });

        _logCard.Controls.Add(_activityGrid);
        _logCard.Controls.Add(_logHeading);
        root.Controls.Add(_logCard, 0, 3);

        Controls.Add(root);
    }

    private static KpiCardWidgets CreateKpiCard(string title, string value, string subtitle, int leftMargin)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(leftMargin, 0, 0, 0)
        };

        var lblTitle = new LabelControl
        {
            Dock = DockStyle.Top,
            Height = 20,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = title,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
                TextOptions = { VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        var lblValue = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = value,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
                TextOptions = { VAlignment = VertAlignment.Center, Trimming = Trimming.EllipsisCharacter, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        var lblSubtitle = new LabelControl
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = subtitle,
            Appearance =
            {
                Font = new Font("Segoe UI", 8.25f),
                TextOptions = { VAlignment = VertAlignment.Center, Trimming = Trimming.EllipsisCharacter, HotkeyPrefix = HKeyPrefix.None },
                Options = { UseTextOptions = true }
            }
        };

        panel.Controls.Add(lblValue);
        panel.Controls.Add(lblSubtitle);
        panel.Controls.Add(lblTitle);

        return new KpiCardWidgets(panel, lblTitle, lblValue, lblSubtitle);
    }

    public async Task RefreshDataAsync()
    {
        try
        {
            var stats = await _trackService.GetStatisticsAsync(topCount: 8);
            var logs = await _activityLogService.GetRecentAsync(40);

            // Update KPI cards
            _kpiCards[0].ValueLabel.Text = stats.TotalTracks.ToString("N0");
            _kpiCards[0].SubtitleLabel.Text = $"{stats.TotalLibrarySizeKb / 1024.0:0.0} MB toplam boyut";

            _kpiCards[1].ValueLabel.Text = $"{stats.AssignedSlots} / {stats.TotalSlots}";
            _kpiCards[1].SubtitleLabel.Text = $"{stats.TotalCategories} aktif kategori";

            _kpiCards[2].ValueLabel.Text = stats.TotalPlayCount.ToString("N0");
            _kpiCards[2].SubtitleLabel.Text = $"{stats.TotalVoicePresets} ses preseti ({stats.AiGeneratedPresets} AI)";

            var topTrack = stats.TopTracks.FirstOrDefault();
            _kpiCards[3].ValueLabel.Text = topTrack is not null ? topTrack.Title : "—";
            _kpiCards[3].SubtitleLabel.Text = topTrack is not null
                ? $"{topTrack.PlayCount} kez çalındı ({topTrack.CategoryName})"
                : "Henüz oynatma yok";

            BindTopTracksBarChart(stats.TopTracks);
            BindCategoryDoughnutChart(stats.CategoryBreakdown);

            _activityGrid.DataSource = logs.Select(ActivityLogRow.FromEntity).ToList();
            _activityGridView.RefreshData();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Analitik Veriler Yüklenemedi", ex.Message);
        }
    }

    private void BindTopTracksBarChart(IReadOnlyList<TopTrackStatDto> topTracks)
    {
        _topTracksChart.Series.Clear();
        _topTracksChart.Titles.Clear();

        var title = new ChartTitle
        {
            Text = "En Çok Çalınan Sesler",
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
            TextColor = _palette.Text,
            Alignment = StringAlignment.Near
        };
        _topTracksChart.Titles.Add(title);

        var series = new Series("Oynatma Sayısı", ViewType.Bar);
        foreach (var item in topTracks)
        {
            var shortName = item.Title.Length > 16 ? item.Title[..15] + "…" : item.Title;
            series.Points.Add(new SeriesPoint(shortName, item.PlayCount));
        }

        if (series.View is SideBySideBarSeriesView barView)
        {
            barView.Color = _palette.Accent;
            barView.FillStyle.FillMode = FillMode.Solid;
            barView.Border.Visibility = DefaultBoolean.False;
            barView.BarWidth = 0.6;
        }

        series.LabelsVisibility = DefaultBoolean.True;
        series.Label.TextPattern = "{V:N0}";
        series.Label.TextColor = _palette.Text;
        series.Label.BackColor = Color.Transparent;
        series.Label.Border.Visibility = DefaultBoolean.False;

        _topTracksChart.Series.Add(series);
        StyleChartSurfaces(_topTracksChart);
    }

    private void BindCategoryDoughnutChart(IReadOnlyList<CategoryStatDto> categories)
    {
        _categoryChart.Series.Clear();
        _categoryChart.Titles.Clear();
        _categoryColorMap.Clear();

        var title = new ChartTitle
        {
            Text = "Kategori Dağılımı",
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
            TextColor = _palette.Text,
            Alignment = StringAlignment.Near
        };
        _categoryChart.Titles.Add(title);

        var series = new Series("Kategoriler", ViewType.Doughnut);
        foreach (var cat in categories)
        {
            var value = Math.Max(cat.TrackCount, 0);
            if (value == 0 && categories.Any(c => c.TrackCount > 0))
            {
                continue;
            }

            var catColor = StudioThemeManager.Hex(cat.ColorHex);
            _categoryColorMap[cat.CategoryName] = catColor;
            var point = new SeriesPoint(cat.CategoryName, value) { Color = catColor };
            series.Points.Add(point);
        }

        if (series.View is DoughnutSeriesView doughnutView)
        {
            doughnutView.HoleRadiusPercent = 54;
            doughnutView.FillStyle.FillMode = FillMode.Solid;
            doughnutView.Border.Color = _palette.Surface;
            doughnutView.Border.Thickness = 2;
        }

        series.LabelsVisibility = DefaultBoolean.True;
        series.Label.TextPattern = "{A}: {V}";
        series.Label.TextColor = _palette.Text;
        series.Label.BackColor = Color.Transparent;
        series.Label.Border.Visibility = DefaultBoolean.False;
        series.LegendTextPattern = "{A} ({VP:P0})";

        _categoryChart.Legend.Visibility = DefaultBoolean.True;
        _categoryChart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.RightOutside;
        _categoryChart.Legend.AlignmentVertical = LegendAlignmentVertical.Center;

        _categoryChart.Series.Add(series);
        StyleChartSurfaces(_categoryChart);
    }

    private void OnCategoryChartCustomDrawSeriesPoint(object? sender, CustomDrawSeriesPointEventArgs e)
    {
        if (_categoryColorMap.TryGetValue(e.SeriesPoint.Argument, out var color))
        {
            e.SeriesDrawOptions.Color = color;
            e.LegendDrawOptions.Color = color;
        }
    }

    private void StyleChartSurfaces(ChartControl chart)
    {
        chart.BackColor = _palette.Surface;
        chart.AppearanceName = _palette.Mode == MicBridge.Core.Enums.StudioThemeMode.Dark ? "Dark" : "Light";

        foreach (ChartTitle title in chart.Titles)
        {
            title.TextColor = _palette.Text;
        }

        chart.Legend.BackColor = _palette.Surface;
        chart.Legend.TextColor = _palette.Secondary;
        chart.Legend.Border.Visibility = DefaultBoolean.False;

        if (chart.Diagram is XYDiagram xy)
        {
            xy.DefaultPane.BackColor = _palette.Surface;
            xy.DefaultPane.BorderColor = _palette.Border;

            xy.AxisX.Color = _palette.Border;
            xy.AxisX.Label.Visible = true;
            xy.AxisX.Label.TextColor = _palette.Secondary;
            xy.AxisX.Label.Font = new Font("Segoe UI", 8.25f);
            xy.AxisX.Label.Angle = -25;
            xy.AxisX.Label.EnableAntialiasing = DefaultBoolean.True;
            xy.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;
            xy.AxisX.Label.ResolveOverlappingOptions.AllowRotate = true;
            xy.AxisX.Label.ResolveOverlappingOptions.AllowStagger = false;
            xy.AxisX.GridLines.Color = _palette.Border;

            xy.AxisY.Color = _palette.Border;
            xy.AxisY.Label.TextColor = _palette.Secondary;
            xy.AxisY.GridLines.Color = _palette.Border;
        }
    }

    private async Task<StudioUsageReport> BuildReportAsync()
    {
        var stats = await _trackService.GetStatisticsAsync(topCount: 10);
        var tracks = await _trackService.GetAllAsync();
        var slots = await _soundboardService.GetAllSlotsAsync();
        return new StudioUsageReport(stats, tracks, slots);
    }

    public async Task ShowReportPreviewAsync()
    {
        try
        {
            using var report = await BuildReportAsync();
            using var printTool = new ReportPrintTool(report);
            printTool.ShowPreviewDialog();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Rapor Önizleme Hatası", ex.Message);
        }
    }

    public async Task ExportReportPdfAsync()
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
            using var report = await BuildReportAsync();
            report.ExportToPdf(dialog.FileName);
            _notifications.ShowSuccess("PDF Raporu Oluşturuldu", $"Rapor kaydedildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("PDF Rapor Hatası", ex.Message);
        }
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        StudioThemeManager.StylePanelCard(_headerPanel, _palette);
        _headerTitle.Appearance.ForeColor = _palette.Text;
        _headerTitle.Appearance.Options.UseForeColor = true;

        StudioThemeManager.StyleButton(_btnPreviewReport, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnExportPdf, _palette);
        StudioThemeManager.StyleButton(_btnRefresh, _palette);

        var primaryIconColor = StudioPaletteTokens.RelativeLuminance(_palette.Accent) > 0.55
            ? Color.FromArgb(16, 16, 20)
            : Color.White;
        _btnPreviewReport.ImageOptions.SvgImage = StudioSvgIcons.Get("report", primaryIconColor);
        _btnExportPdf.ImageOptions.SvgImage = StudioSvgIcons.Get("export", _palette.Accent);

        foreach (var card in _kpiCards)
        {
            StudioThemeManager.StylePanelCard(card.CardPanel, _palette);
            card.TitleLabel.Appearance.ForeColor = _palette.Muted;
            card.TitleLabel.Appearance.Options.UseForeColor = true;
            card.ValueLabel.Appearance.ForeColor = _palette.Text;
            card.ValueLabel.Appearance.Options.UseForeColor = true;
            card.SubtitleLabel.Appearance.ForeColor = _palette.Secondary;
            card.SubtitleLabel.Appearance.Options.UseForeColor = true;
        }

        StudioThemeManager.StylePanelCard(_barChartCard, _palette);
        StudioThemeManager.StylePanelCard(_doughnutChartCard, _palette);
        StudioThemeManager.StylePanelCard(_logCard, _palette);

        _logHeading.Appearance.ForeColor = _palette.Text;
        _logHeading.Appearance.Options.UseForeColor = true;

        StudioThemeManager.StyleGridView(_activityGridView, _palette);
        StyleChartSurfaces(_topTracksChart);
        StyleChartSurfaces(_categoryChart);
    }

    private sealed record KpiCardWidgets(
        PanelControl CardPanel,
        LabelControl TitleLabel,
        LabelControl ValueLabel,
        LabelControl SubtitleLabel);

    private sealed class ActivityLogRow
    {
        public string TimestampText { get; init; } = string.Empty;
        public string ActionTypeText { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Details { get; init; } = string.Empty;

        public static ActivityLogRow FromEntity(ActivityLog log) => new()
        {
            TimestampText = log.Timestamp.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"),
            ActionTypeText = log.ActionType.ToString(),
            Description = log.Description,
            Details = log.Details ?? "—"
        };
    }
}
