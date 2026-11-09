using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;
using MicBridge.UI.Reports;

namespace MicBridge.UI.Forms;

/// <summary>"Raporlar" sekmesi: kullanım istatistiği ve kütüphane dökümü raporlarını önizler ve PDF olarak kaydeder.</summary>
public partial class MainStudioRibbonForm
{
    private void BuildReportsPage()
    {
        var usagePreview = LibraryButton("Kullanım İstatistiği (PDF)", "svgimages/reports/preview.svg", () => PreviewReportAsync(CreateUsageReportAsync));
        var inventoryPreview = LibraryButton("Kütüphane Dökümü", "svgimages/reports/preview.svg", () => PreviewReportAsync(CreateInventoryReportAsync));
        var usageSave = LibraryButton("İstatistiği PDF Olarak Kaydet", "svgimages/export/exporttopdf.svg",
            () => SaveReportPdfAsync(CreateUsageReportAsync, "MicBridge_KullanimIstatistigi.pdf"));
        var inventorySave = LibraryButton("Dökümü PDF Olarak Kaydet", "svgimages/export/exporttopdf.svg",
            () => SaveReportPdfAsync(CreateInventoryReportAsync, "MicBridge_KutuphaneDokumu.pdf"));

        var preview = new RibbonPageGroup("Önizleme");
        preview.ItemLinks.AddRange(new BarItem[] { usagePreview, inventoryPreview });
        var save = new RibbonPageGroup("PDF");
        save.ItemLinks.AddRange(new BarItem[] { usageSave, inventorySave });
        pageReports.Groups.AddRange(new[] { preview, save });
    }

    private async Task<XtraReport> CreateUsageReportAsync()
    {
        await using var scope = _services.CreateScope();
        return new UsageStatisticsReport(await scope.Reports.GetUsageReportAsync());
    }

    private async Task<XtraReport> CreateInventoryReportAsync()
    {
        await using var scope = _services.CreateScope();
        return new LibraryInventoryReport(await scope.Reports.GetLibraryInventoryAsync());
    }

    // The preview dialog has PDF export built in.
    private Task PreviewReportAsync(Func<Task<XtraReport>> create) => RunSafeAsync(async () =>
    {
        using var report = await create();
        using var tool = new ReportPrintTool(report);
        tool.ShowRibbonPreviewDialog();
    });

    private Task SaveReportPdfAsync(Func<Task<XtraReport>> create, string suggestedName) => RunSafeAsync(async () =>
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
        ShowInfo($"Rapor PDF olarak kaydedildi:\n{dialog.FileName}");
    });
}
