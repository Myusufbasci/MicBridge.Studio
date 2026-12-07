using MicBridge.Core.Theme;

namespace MicBridge.UI.Theme;

/// <summary>
/// Implemented by forms and user controls that react dynamically to studio theme and accent changes.
/// </summary>
public interface IStudioThemeAware
{
    void ApplyTheme(StudioPalette palette);
}
