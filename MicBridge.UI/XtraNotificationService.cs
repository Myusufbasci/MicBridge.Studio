using DevExpress.XtraEditors;
using MicBridge.Core.Interfaces;

namespace MicBridge.UI;

/// <summary>Bildirimleri DevExpress <see cref="XtraMessageBox"/> ile gösterir.</summary>
public class XtraNotificationService : INotificationService
{
    private const string Caption = "MicBridge Studio";
    private readonly IWin32Window? _owner;

    public XtraNotificationService(IWin32Window? owner = null) => _owner = owner;

    public void ShowInfo(string message) => Show(message, MessageBoxIcon.Information);
    public void ShowWarning(string message) => Show(message, MessageBoxIcon.Warning);
    public void ShowError(string message) => Show(message, MessageBoxIcon.Error);

    private void Show(string message, MessageBoxIcon icon) =>
        XtraMessageBox.Show(_owner, message, Caption, MessageBoxButtons.OK, icon);
}
