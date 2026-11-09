namespace MicBridge.Core.Interfaces;

/// <summary>
/// Kullanıcı arayüzünde bildirim ve uyarı kutularını tetikleyen servis arayüzü.
/// </summary>
public interface INotificationService
{
    void ShowInfo(string message);
    void ShowWarning(string message);
    void ShowError(string message);
}
