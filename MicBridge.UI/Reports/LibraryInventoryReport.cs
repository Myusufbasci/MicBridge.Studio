using System.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using MicBridge.Business.Services;
using MicBridge.Core.Dtos;

namespace MicBridge.UI.Reports;

/// <summary>"Kütüphane Dökümü": ses parçalarını kategoriye göre gruplar, grup ve genel toplamları gösterir.</summary>
public sealed class LibraryInventoryReport : StudioReportBase
{
    // Column widths add up to ContentWidth.
    private const float TitleW = 175, TagsW = 170, DurationW = 55, FormatW = 55, SizeW = 82, PlaysW = 90;

    public LibraryInventoryReport(IReadOnlyList<LibraryInventoryRow> rows) : base("MicBridge Studio — Kütüphane Dökümü")
    {
        DataSource = rows.ToList();
        if (rows.Count == 0)
        {
            // An empty data source still prints one detail row, so it carries the message instead of blank bands.
            var empty = new DetailBand { HeightF = 30f };
            empty.Controls.Add(Label("Kütüphanede henüz ses yok.", new RectangleF(0, 4, ContentWidth, 22), foreColor: Color.DimGray));
            Bands.Add(empty);
            return;
        }

        Bands.Add(CreateColumnHeader());
        Bands.Add(CreateCategoryHeader());
        Bands.Add(CreateDetail());
        Bands.Add(CreateCategoryFooter());
        Bands.Add(CreateReportFooter());
    }

    private static PageHeaderBand CreateColumnHeader()
    {
        var band = new PageHeaderBand { HeightF = 26f };
        band.Controls.AddRange(HeaderRow(2f,
            ("Başlık", TitleW, AlignLeft), ("Etiketler", TagsW, AlignLeft), ("Süre", DurationW, AlignRight),
            ("Format", FormatW, AlignLeft), ("Boyut", SizeW, AlignRight), ("Çalma Sayısı", PlaysW, AlignRight)).ToArray());
        return band;
    }

    private static GroupHeaderBand CreateCategoryHeader()
    {
        // Rows arrive sorted by category, so the group keeps the incoming order instead of re-sorting.
        var band = new GroupHeaderBand { HeightF = 26f };
        band.GroupFields.Add(new GroupField("CategoryName", XRColumnSortOrder.None));
        band.Controls.Add(Bound("[CategoryName]", new RectangleF(0, 2, ContentWidth, 22), bold: true, backColor: GroupBack));
        return band;
    }

    private static DetailBand CreateDetail()
    {
        var band = new DetailBand { HeightF = 20f };
        float x = 0;
        band.Controls.Add(Bound("[Title]", new RectangleF(x, 0, TitleW, 20)));
        band.Controls.Add(Bound("[Tags]", new RectangleF(x += TitleW, 0, TagsW, 20)));
        band.Controls.Add(Bound("[DurationText]", new RectangleF(x += TagsW, 0, DurationW, 20), align: AlignRight));
        band.Controls.Add(Bound("[Format]", new RectangleF(x += DurationW, 0, FormatW, 20)));
        band.Controls.Add(Bound("[SizeKb]", new RectangleF(x += FormatW, 0, SizeW, 20), "{0:N0} KB", align: AlignRight));
        band.Controls.Add(Bound("[PlayCount]", new RectangleF(x += SizeW, 0, PlaysW, 20), align: AlignRight));
        return band;
    }

    private static GroupFooterBand CreateCategoryFooter()
    {
        var band = new GroupFooterBand { HeightF = 30f };
        band.Controls.Add(Summed("CategoryName", SummaryFunc.Count, SummaryRunning.Group, new RectangleF(0, 2, 220, 22), "Kategori toplamı: {0} ses"));
        band.Controls.Add(Summed("DurationSeconds", SummaryFunc.Sum, SummaryRunning.Group, new RectangleF(220, 2, ContentWidth - 220, 22),
            "Toplam süre: {0}", ReportService.FormatDuration, AlignRight));
        return band;
    }

    private static ReportFooterBand CreateReportFooter()
    {
        var band = new ReportFooterBand { HeightF = 52f };
        band.Controls.Add(Label("GENEL TOPLAM", new RectangleF(0, 8, 130, 22), 9f, bold: true, backColor: HeaderBack, foreColor: Color.White));
        band.Controls.Add(Summed("Title", SummaryFunc.Count, SummaryRunning.Report, new RectangleF(130, 8, 100, 22), "{0} ses"));
        band.Controls.Add(Summed("DurationSeconds", SummaryFunc.Sum, SummaryRunning.Report, new RectangleF(230, 8, 150, 22),
            "Süre: {0}", ReportService.FormatDuration));
        band.Controls.Add(Summed("SizeKb", SummaryFunc.Sum, SummaryRunning.Report, new RectangleF(380, 8, 130, 22), "{0:N0} KB", align: AlignRight));
        band.Controls.Add(Summed("PlayCount", SummaryFunc.Sum, SummaryRunning.Report, new RectangleF(510, 8, ContentWidth - 510, 22), "{0} çalma", align: AlignRight));
        return band;
    }
}
