namespace MicBridge.Core.Enums;

/// <summary>
/// Supported unified studio color themes shared between Android and Windows Studio.
/// </summary>
public enum StudioThemeMode
{
    /// <summary>Obsidian Emerald high-contrast dark studio theme (default).</summary>
    Dark = 0,

    /// <summary>Eye-friendly analog Warm Cream light studio theme.</summary>
    WarmCream = 1,

    /// <summary>Follows the Windows system app light/dark theme dynamically.</summary>
    System = 2
}
