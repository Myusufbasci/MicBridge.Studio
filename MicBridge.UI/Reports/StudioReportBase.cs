using System.Drawing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace MicBridge.UI.Reports;

/// <summary>
/// MicBridge raporlarının ortak temeli: A4 sayfa, başlık bandı, sayfa numarası ve kod ile etiket üretme yardımcıları.
/// Raporlar .repx tasarımcısı olmadan tamamen kodla kurulur.
/// </summary>
public abstract class StudioReportBase : XtraReport
{
    /// <summary>A4 genişliği eksi iki kenar boşluğu (1/100 inç).</summary>
    protected const float ContentWidth = 627f;

    protected static readonly Color HeaderBack = Color.FromArgb(45, 55, 72);
    protected static readonly Color GroupBack = Color.FromArgb(226, 232, 240);
    protected static readonly Color FooterBack = Color.FromArgb(241, 245, 249);

    protected StudioReportBase(string title)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(100, 100, 100, 100);
        Font = new DXFont("Segoe UI", 9f);
        Bands.Add(CreateTitleBand(title));
        Bands.Add(CreatePageFooter());
    }

    private static ReportHeaderBand CreateTitleBand(string title)
    {
        var band = new ReportHeaderBand { HeightF = 60f };
        band.Controls.Add(Label(title, new RectangleF(0, 0, ContentWidth, 32), 16f, bold: true));
        band.Controls.Add(Label($"Oluşturulma tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}",
            new RectangleF(0, 34, ContentWidth, 18), 9f, foreColor: Color.DimGray));
        return band;
    }

    private static PageFooterBand CreatePageFooter()
    {
        var band = new PageFooterBand { HeightF = 24f };
        band.Controls.Add(new XRPageInfo
        {
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            BoundsF = new RectangleF(0, 4, ContentWidth, 18),
            TextAlignment = TextAlignment.MiddleRight,
            ForeColor = Color.DimGray
        });
        return band;
    }

    protected static XRLabel Label(string text, RectangleF bounds, float size = 9f, bool bold = false,
        TextAlignment align = TextAlignment.MiddleLeft, Color? foreColor = null, Color? backColor = null)
    {
        var label = new XRLabel
        {
            Text = text,
            BoundsF = bounds,
            Font = new DXFont("Segoe UI", size, bold ? DXFontStyle.Bold : DXFontStyle.Regular),
            TextAlignment = align,
            Padding = new PaddingInfo(4, 4, 0, 0),
            ForeColor = foreColor ?? Color.Black
        };
        if (backColor is { } back) label.BackColor = back;
        return label;
    }

    /// <summary>Metni bir ifadeye bağlar; <paramref name="format"/> verilirse "{0:...}" biçimi uygulanır.</summary>
    protected static XRLabel Bound(string expression, RectangleF bounds, string? format = null, bool bold = false,
        TextAlignment align = TextAlignment.MiddleLeft, Color? backColor = null)
    {
        var label = Label(string.Empty, bounds, 9f, bold, align, backColor: backColor);
        label.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", expression));
        if (format != null) label.TextFormatString = format;
        return label;
    }

    /// <summary>Sütun başlıklarını koyu zeminli tek satır olarak üretir; <paramref name="columns"/> (başlık, genişlik, hizalama) üçlüleridir.</summary>
    protected static IEnumerable<XRLabel> HeaderRow(float top, params (string Text, float Width, TextAlignment Align)[] columns)
    {
        float x = 0;
        foreach (var (text, width, align) in columns)
        {
            yield return Label(text, new RectangleF(x, top, width, 22), 9f, bold: true, align, Color.White, HeaderBack);
            x += width;
        }
    }

    /// <summary>Hizalama kısaltması: sayılar sağa, metinler sola.</summary>
    protected static TextAlignment AlignRight => TextAlignment.MiddleRight;

    protected static TextAlignment AlignLeft => TextAlignment.MiddleLeft;

    /// <summary>
    /// Bir alanın grup veya rapor düzeyindeki özetini gösterir. <paramref name="toText"/> verilirse özet değeri onunla biçimlenir
    /// (örn. saniye toplamını "ss:dd:ss" yapmak için); verilmezse <paramref name="format"/> uygulanır.
    /// </summary>
    protected static XRLabel Summed(string field, SummaryFunc func, SummaryRunning running, RectangleF bounds,
        string? format = null, Func<double, string>? toText = null, TextAlignment align = TextAlignment.MiddleLeft)
    {
        var label = Label(string.Empty, bounds, 9f, bold: true, align, backColor: FooterBack);
        label.DataBindings.Add("Text", null, field);
        label.Summary = new XRSummary(running, func);
        if (format != null) label.TextFormatString = format;
        if (toText != null)
        {
            label.SummaryCalculated += (_, e) =>
            {
                e.Text = string.Format(format ?? "{0}", toText(Convert.ToDouble(e.Value)));
            };
        }
        return label;
    }
}
