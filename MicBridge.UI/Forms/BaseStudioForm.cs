using System;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using MicBridge.Core.Localization;
using MicBridge.Core.Theme;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// OOP base form for MicBridge Studio windows providing automatic theme and language subscriptions
/// and recursive <see cref="IStudioThemeAware"/> / <see cref="IStudioLanguageAware"/> propagation to child controls.
/// </summary>
public class BaseStudioForm : XtraForm, IStudioThemeAware, IStudioLanguageAware
{
    private bool _subscribedToTheme;
    private bool _subscribedToLanguage;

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

        if (!_subscribedToLanguage)
        {
            StudioLocalizationManager.LanguageChanged += OnStudioLanguageChanged;
            _subscribedToLanguage = true;
        }

        ApplyLanguage();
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

    private void OnStudioLanguageChanged(StudioLanguage _)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke((Action)ApplyLanguage);
            }
            catch
            {
                // Ignore if closing.
            }
        }
        else
        {
            ApplyLanguage();
        }
    }

    public virtual void ApplyTheme(StudioPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        BackColor = palette.Background;
        ForeColor = palette.Text;
        ApplyThemeToChildren(this, palette);
    }

    public virtual void ApplyLanguage()
    {
        var targetRtl = StudioLocalizationManager.IsRtl
            ? System.Windows.Forms.RightToLeft.Yes
            : System.Windows.Forms.RightToLeft.No;
        if (RightToLeft != targetRtl)
        {
            RightToLeft = targetRtl;
        }

        ApplyLanguageToChildren(this);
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

    protected static void ApplyLanguageToChildren(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is IStudioLanguageAware langAware)
            {
                langAware.ApplyLanguage();
            }
            else if (child.HasChildren)
            {
                ApplyLanguageToChildren(child);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_subscribedToTheme)
            {
                StudioThemeManager.ThemeChanged -= OnStudioThemeChanged;
                _subscribedToTheme = false;
            }

            if (_subscribedToLanguage)
            {
                StudioLocalizationManager.LanguageChanged -= OnStudioLanguageChanged;
                _subscribedToLanguage = false;
            }
        }

        base.Dispose(disposing);
    }
}
