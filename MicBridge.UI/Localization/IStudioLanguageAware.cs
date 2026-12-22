namespace MicBridge.UI.Localization;

/// <summary>
/// Implemented by forms and user controls that refresh their visible text and layout direction
/// dynamically whenever the active display language changes.
/// </summary>
public interface IStudioLanguageAware
{
    void ApplyLanguage();
}
