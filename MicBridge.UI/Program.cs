using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Forms;

namespace MicBridge.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        DevExpress.XtraEditors.Controls.Localizer.Active = new TurkishEditorsLocalizer();
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkishGridLocalizer();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnhandled(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            ShowUnhandled(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));

        AppServices services;
        try
        {
            services = AppServices.Create();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                "MicBridge Studio başlatılamadı. Veritabanı oluşturulamadı veya ses motoru hazırlanamadı.\n\n" +
                $"Ayrıntı: {DescribeError(ex)}",
                "Başlatma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (services)
            Application.Run(new MainStudioRibbonForm(services));
    }

    /// <summary>Özel istisnalarda Türkçe kullanıcı mesajını, diğerlerinde kısa bir açıklamayı döndürür.</summary>
    public static string DescribeError(Exception ex) => ex switch
    {
        MicBridgeException mb => mb.UserMessage,
        AggregateException { InnerException: { } inner } => DescribeError(inner),
        _ => ex.Message
    };

    private static void ShowUnhandled(Exception ex)
    {
        var message = ex is MicBridgeException mb
            ? mb.UserMessage
            : $"Beklenmeyen bir hata oluştu. İşleminiz tamamlanamamış olabilir.\n\nAyrıntı: {ex.Message}";
        XtraMessageBox.Show(message, "MicBridge Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
