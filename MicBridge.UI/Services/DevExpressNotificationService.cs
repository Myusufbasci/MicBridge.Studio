using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraBars.Alerter;
using MicBridge.Core.Interfaces;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Services;

/// <summary>
/// Thread-safe DevExpress AlertControl notification service styled with the active StudioPalette.
/// </summary>
public sealed class DevExpressNotificationService : INotificationService, IDisposable
{
    private readonly AlertControl _alertControl;
    private Form? _hostForm;

    public bool SuppressNotifications { get; set; }

    public DevExpressNotificationService()
    {
        _alertControl = new AlertControl
        {
            FormLocation = AlertFormLocation.BottomRight,
            AutoFormDelay = 3500,
            ShowPinButton = false,
            ShowCloseButton = true,
            AllowHtmlText = true,
            FormShowingEffect = AlertFormShowingEffect.MoveVertical,
            FormDisplaySpeed = AlertFormDisplaySpeed.Fast
        };
        _alertControl.BeforeFormShow += OnBeforeFormShow;
    }

    public void SetHostForm(Form hostForm)
    {
        _hostForm = hostForm;
    }

    public void ShowInfo(string title, string message) =>
        ShowInternal(title, message, "broadcast", StudioThemeManager.CurrentPalette.Accent);

    public void ShowSuccess(string title, string message) =>
        ShowInternal(title, message, "sparkle", StudioThemeManager.CurrentPalette.Accent);

    public void ShowWarning(string title, string message) =>
        ShowInternal(title, message, "effects", StudioThemeManager.CurrentPalette.Amber);

    public void ShowError(string title, string message) =>
        ShowInternal(title, message, "panic", StudioThemeManager.CurrentPalette.Danger);

    private void ShowInternal(string title, string message, string iconKey, Color accentColor)
    {
        if (SuppressNotifications)
        {
            return;
        }

        var owner = _hostForm ?? (Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null);
        if (owner is null || owner.IsDisposed || !owner.IsHandleCreated)
        {
            return;
        }

        void Display()
        {
            if (SuppressNotifications || owner.IsDisposed || !owner.IsHandleCreated)
            {
                return;
            }

            try
            {
                var info = new AlertInfo(title, message)
                {
                    ImageOptions =
                    {
                        SvgImage = StudioSvgIcons.Get(iconKey, accentColor),
                        SvgImageSize = new Size(22, 22)
                    }
                };
                _alertControl.Show(owner, info);
            }
            catch
            {
                // Suppress transient UI-shutdown alert errors gracefully.
            }
        }

        if (owner.InvokeRequired)
        {
            try
            {
                owner.BeginInvoke((Action)Display);
            }
            catch
            {
                // Ignore if owner handle closed concurrently.
            }
        }
        else
        {
            Display();
        }
    }

    private void OnBeforeFormShow(object? sender, AlertFormEventArgs e)
    {
        var p = StudioThemeManager.CurrentPalette;
        _alertControl.AppearanceCaption.ForeColor = p.Text;
        _alertControl.AppearanceCaption.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        _alertControl.AppearanceCaption.Options.UseForeColor = true;
        _alertControl.AppearanceCaption.Options.UseFont = true;

        _alertControl.AppearanceText.ForeColor = p.Secondary;
        _alertControl.AppearanceText.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _alertControl.AppearanceText.Options.UseForeColor = true;
        _alertControl.AppearanceText.Options.UseFont = true;
    }

    public void Dispose()
    {
        _alertControl.BeforeFormShow -= OnBeforeFormShow;
        _alertControl.Dispose();
    }
}
