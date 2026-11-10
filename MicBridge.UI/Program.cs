using DevExpress.XtraEditors;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Theme;

namespace MicBridge.UI;

internal static class Program
{
    private const string InstanceMutexName = @"Local\MicBridgeStudio.SingleInstance";

    [STAThread]
    private static void Main()
    {
        // A second launch must not open a second engine on the same audio device; it wakes the running deck instead.
        using var instance = new Mutex(true, InstanceMutexName, out bool firstInstance);
        if (!firstInstance)
        {
            HotkeyWindow.SignalRunningInstance();
            return;
        }

        ApplicationConfiguration.Initialize();
        StudioTheme.Apply();
        DevExpress.XtraEditors.Controls.Localizer.Active = new TurkishEditorsLocalizer();
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkishGridLocalizer();
        DevExpress.Dialogs.Core.Localization.DialogsLocalizer.Active = new TurkishDialogsLocalizer();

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
            Application.Run(new StudioAppContext(services));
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
