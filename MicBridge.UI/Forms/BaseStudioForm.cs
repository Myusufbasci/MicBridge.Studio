using System;
using System.Windows.Forms;
using DevExpress.XtraBars.Ribbon;
using MicBridge.Core.Theme;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// OOP base form for MicBridge Studio windows providing automatic theme subscription
/// and recursive <see cref="IStudioThemeAware"/> propagation to child controls.
/// </summary>
public class BaseStudioForm : RibbonForm, IStudioThemeAware
{
    private bool _subscribedToTheme;

    public BaseStudioForm()
    {
        StartPosition = FormStartPosition.CenterScreen;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (!_subscribedToTheme)
        {
            StudioThemeManager.ThemeChanged += OnStudioThemeChanged;
            _subscribedToTheme = true;
        }

        ApplyTheme(StudioThemeManager.CurrentPalette);
    }

    private void OnStudioThemeChanged(StudioPalette palette)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke((Action)(() => ApplyTheme(palette)));
            }
            catch
            {
                // Ignore if closing.
            }
        }
        else
        {
            ApplyTheme(palette);
        }
    }

    public virtual void ApplyTheme(StudioPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        BackColor = palette.Background;
        ForeColor = palette.Text;
        ApplyThemeToChildren(this, palette);
    }

    protected static void ApplyThemeToChildren(Control parent, StudioPalette palette)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is IStudioThemeAware themeAware)
            {
                themeAware.ApplyTheme(palette);
            }
            else if (child.HasChildren)
            {
                ApplyThemeToChildren(child, palette);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _subscribedToTheme)
        {
            StudioThemeManager.ThemeChanged -= OnStudioThemeChanged;
            _subscribedToTheme = false;
        }

        base.Dispose(disposing);
    }
}
