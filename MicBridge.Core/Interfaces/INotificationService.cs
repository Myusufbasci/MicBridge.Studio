namespace MicBridge.Core.Interfaces;

/// <summary>
/// UI-agnostic notification service implemented in MicBridge.UI via DevExpress AlertControl / ToastNotificationsManager.
/// </summary>
public interface INotificationService
{
    void ShowInfo(string title, string message);
    void ShowSuccess(string title, string message);
    void ShowWarning(string title, string message);
    void ShowError(string title, string message);
}
