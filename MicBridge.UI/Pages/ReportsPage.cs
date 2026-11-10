using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;
using MicBridge.UI.Controls;
using MicBridge.UI.Reports;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>"Raporlar" sayfası: kullanım istatistiği ve kütüphane dökümü raporlarını önizler ve PDF olarak kaydeder.</summary>
public sealed class ReportsPage : StudioPage
{
    private sealed record ReportCard(string Title, StudioButton Preview, StudioButton Save);

    private readonly List<ReportCard> _cards = new();

    public ReportsPage(StudioController controller) : base(controller, "Raporlar")
    {
        Add("Kullanım İstatistiği", CreateUsageReportAsync, "MicBridge_KullanimIstatistigi.pdf");
        Add("Kütüphane Dökümü", CreateInventoryReportAsync, "MicBridge_KutuphaneDokumu.pdf");
    }

    private void Add(string title, Func<Task<XtraReport>> create, string fileName)
    {
        var preview = new StudioButton { Text = "Önizle", IconName = "file", CanvasColor = StudioTheme.Surface }.FitWidth();
        var save = new StudioButton { Text = "PDF olarak kaydet", IconName = "export", CanvasColor = StudioTheme.Surface }.FitWidth();
        preview.Click += async (_, _) => await PreviewAsync(title, create);
        save.Click += async (_, _) => await SavePdfAsync(create, fileName);
        _cards.Add(new ReportCard(title, preview, save));
        Controls.AddRange(new Control[] { preview, save });
    }

    protected override void LayoutPage()
    {
        int y = ContentTop;
        foreach (var card in _cards)
        {
            card.Save.Location = new Point(Width - PadRight - 16 - card.Save.Width, y + 16);
            card.Preview.Location = new Point(card.Save.Left - 8 - card.Preview.Width, y + 16);
            y += 64 + 12;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int y = ContentTop;
        foreach (var card in _cards)
        {
            var box = new Rectangle(PadLeft, y, Width - PadLeft - PadRight, 64);
            StudioTheme.FillBox(e.Graphics, box, StudioTheme.Surface, StudioTheme.Border, StudioTheme.Radius);
            StudioTheme.DrawText(e.Graphics, card.Title, StudioTheme.Sans(13, semibold: true), StudioTheme.Text, new Rectangle(box.X + 16, box.Y, 400, box.Height));
            y += 64 + 12;
        }
    }

    private async Task<XtraReport> CreateUsageReportAsync()
    {
        await using var scope = Controller.Services.CreateScope();
        return new UsageStatisticsReport(await scope.Reports.GetUsageReportAsync());
    }

    private async Task<XtraReport> CreateInventoryReportAsync()
    {
        await using var scope = Controller.Services.CreateScope();
        return new LibraryInventoryReport(await scope.Reports.GetLibraryInventoryAsync());
    }

    // The preview dialog has PDF export built in.
    private Task PreviewAsync(string title, Func<Task<XtraReport>> create) => RunSafeAsync(async () =>
    {
        using var report = await create();
        using var tool = new ReportPrintTool(report);
        // The default window is a small "Preview" box that shows only the top of the first page.
        tool.PreviewRibbonForm.Text = $"{title} — Önizleme";
        tool.PreviewRibbonForm.Shown += (_, _) => tool.PreviewRibbonForm.WindowState = FormWindowState.Maximized;
        tool.ShowRibbonPreviewDialog();
    });

    private Task SavePdfAsync(Func<Task<XtraReport>> create, string suggestedName) => RunSafeAsync(async () =>
    {
        using var dialog = new XtraSaveFileDialog
        {
            Title = "PDF Olarak Kaydet",
            Filter = "PDF belgesi (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = suggestedName
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        using var report = await create();
        report.ExportToPdf(dialog.FileName);
        Host.ShowInfo($"Rapor PDF olarak kaydedildi:\n{dialog.FileName}");
    });
}
