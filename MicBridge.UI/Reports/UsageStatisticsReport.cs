using System.Collections;
using System.Drawing;
using DevExpress.XtraCharts;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using MicBridge.Core.Dtos;

namespace MicBridge.UI.Reports;

/// <summary>
/// "Kullanım İstatistiği": en çok çalınan parçalar (çubuk grafik ve tablo), etkinlik türü sayıları ve son etkinlikler.
/// Her bölüm kendi veri kaynağına sahip bir ayrıntı raporu bandıdır.
/// </summary>
public sealed class UsageStatisticsReport : StudioReportBase
{
    private const float ChartHeight = 230f;

    public UsageStatisticsReport(UsageReportData data) : base("MicBridge Studio — Kullanım İstatistiği")
    {
        ArgumentNullException.ThrowIfNull(data);
        // A report needs its own detail band; the sections below are detail reports with separate data sources.
        Bands.Add(new DetailBand { HeightF = 0f });
        Bands.Add(CreateTopTracksSection(data.TopTracks));
        Bands.Add(CreateSection("Etkinlik Türlerine Göre Sayılar", data.ActivityCounts.ToList(), "Henüz etkinlik kaydı yok.",
            null,
            new[] { ("Etkinlik Türü", 427f, AlignLeft), ("Kayıt Sayısı", 200f, AlignRight) },
            new[] { Bound("[Label]", new RectangleF(0, 0, 427, 20)), Bound("[Count]", new RectangleF(427, 0, 200, 20), align: AlignRight) }));
        Bands.Add(CreateSection("Son 20 Etkinlik", data.RecentActivity.ToList(), "Henüz etkinlik kaydı yok.",
            null,
            new[] { ("Zaman", 120f, AlignLeft), ("Tür", 85f, AlignLeft), ("Açıklama", 422f, AlignLeft) },
            new[]
            {
                Bound("[Timestamp]", new RectangleF(0, 0, 120, 20), "{0:dd.MM.yyyy HH:mm}"),
                Bound("[ActionLabel]", new RectangleF(120, 0, 85, 20)),
                Bound("[Description]", new RectangleF(205, 0, 422, 20))
            }));
    }

    private static DetailReportBand CreateTopTracksSection(IReadOnlyList<PlayStatistic> top)
    {
        return CreateSection("En Çok Çalınan 10 Parça", top.ToList(), "Henüz çalınma kaydı yok.",
            top.Count > 0 ? CreateChart(top) : null,
            new[] { ("Sıra", 50f, AlignLeft), ("Başlık", 427f, AlignLeft), ("Çalma Sayısı", 150f, AlignRight) },
            new[]
            {
                Bound("[DataSource.CurrentRowIndex] + 1", new RectangleF(0, 0, 50, 20)),
                Bound("[Title]", new RectangleF(50, 0, 427, 20)),
                Bound("[PlayCount]", new RectangleF(477, 0, 150, 20), align: AlignRight)
            });
    }

    /// <summary>Başlık, isteğe bağlı grafik, sütun başlıkları ve satırlardan oluşan bir bölüm üretir.</summary>
    private static DetailReportBand CreateSection(string title, IList rows, string emptyText, XRChart? chart,
        (string Text, float Width, TextAlignment Align)[] columns, XRLabel[] cells)
    {
        var section = new DetailReportBand { DataSource = rows };

        var header = new GroupHeaderBand { HeightF = 34f, RepeatEveryPage = true };
        header.Controls.Add(Label(title, new RectangleF(0, 4, ContentWidth, 26), 12f, bold: true));
        section.Bands.Add(header);

        float top = header.HeightF;
        if (chart != null)
        {
            chart.BoundsF = new RectangleF(0, top, ContentWidth, ChartHeight);
            header.Controls.Add(chart);
            top += ChartHeight + 6;
        }

        if (rows.Count == 0)
        {
            header.Controls.Add(Label(emptyText, new RectangleF(0, top, ContentWidth, 22), foreColor: Color.DimGray));
            header.HeightF = top + 28;
        }
        else
        {
            header.Controls.AddRange(HeaderRow(top, columns).ToArray());
            header.HeightF = top + 26;
        }

        // An empty data source still prints one detail row; hide it so only the empty-state text shows.
        var detail = new DetailBand { HeightF = 20f, Visible = rows.Count > 0 };
        detail.Controls.AddRange(cells);
        section.Bands.Add(detail);
        section.Bands.Add(new GroupFooterBand { HeightF = 16f });
        return section;
    }

    private static XRChart CreateChart(IReadOnlyList<PlayStatistic> top)
    {
        var chart = new XRChart { DataSource = top.ToList() };
        var series = new Series("Çalma Sayısı", ViewType.Bar) { ArgumentDataMember = "Title" };
        series.ValueDataMembers.AddRange("PlayCount");
        series.Label.TextPattern = "{V}";
        if (series.Label is BarSeriesLabel barLabel) barLabel.Position = BarSeriesLabelPosition.Top;
        chart.Series.Add(series);
        chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        if (chart.Diagram is XYDiagram diagram)
        {
            // Horizontal bars keep long track titles readable.
            diagram.Rotated = true;
            diagram.AxisX.Reverse = true;
            // Without this, every other track title is hidden when labels would touch.
            diagram.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;
            diagram.AxisY.WholeRange.AlwaysShowZeroLevel = true;
        }
        return chart;
    }
}
