using DevExpress.LookAndFeel;
using MicBridge.UI.Forms;

namespace MicBridge.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");
        Application.Run(new MainStudioRibbonForm());
    }
}
