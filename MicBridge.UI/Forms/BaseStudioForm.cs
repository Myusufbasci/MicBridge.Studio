using DevExpress.XtraBars.Ribbon;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.UI.Forms;

/// <summary>
/// Stüdyo pencerelerinin ortak temeli: güvenli asenkron işlem çalıştırma ve kullanıcı bildirimleri.
/// </summary>
public class BaseStudioForm : RibbonForm, INotificationService
{
    private readonly INotificationService _notifications;

    public BaseStudioForm()
    {
        _notifications = new XtraNotificationService(this);
    }

    /// <summary>
    /// İşlemi bekleme imleciyle çalıştırır; özel istisnaları Türkçe mesajıyla, diğerlerini genel bir hata olarak gösterir.
    /// </summary>
    protected async Task RunSafeAsync(Func<Task> action)
    {
        UseWaitCursor = true;
        try
        {
            await action();
        }
        catch (MicBridgeException ex)
        {
            ShowWarning(ex.UserMessage);
        }
        catch (Exception ex)
        {
            ShowError($"İşlem tamamlanamadı.\n\nAyrıntı: {Program.DescribeError(ex)}");
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    public void ShowInfo(string message) => _notifications.ShowInfo(message);
    public void ShowWarning(string message) => _notifications.ShowWarning(message);
    public void ShowError(string message) => _notifications.ShowError(message);
}
