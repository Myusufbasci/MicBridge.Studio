using System;

namespace MicBridge.Core.Theme;

/// <summary>
/// Centralized logical-pixel corner radius and inset geometry tokens shared across
/// MicBridge Studio surfaces, pads, buttons, and status pills, with DPI-aware scaling helpers.
/// </summary>
public static class StudioShapeTokens
{
    public const int BaseDpi = 96;

    /// <summary>12-pad Soundboard card corner radius (logical px, within 12-16px target).</summary>
    public const int PadCornerRadiusPx = 14;

    /// <summary>Top colored accent strip height and pill radius nested inside Soundboard cards.</summary>
    public const int PadStripHeightPx = 4;
    public const int PadStripCornerRadiusPx = 2;
    public const int PadStripHorizontalInsetPx = 14;

    /// <summary>Playback progress bar height and radius nested inside Soundboard cards.</summary>
    public const int PadProgressHeightPx = 4;
    public const int PadProgressCornerRadiusPx = 2;

    /// <summary>Inner badge/keycap corner radii inside Soundboard cards.</summary>
    public const int PadPillCornerRadiusPx = 6;
    public const int PadBadgeCornerRadiusPx = 5;

    /// <summary>Section card corner radius for PanelControl cards (Live Mixer, Library, AI, Settings).</summary>
    public const int CardCornerRadiusPx = 12;

    /// <summary>Standard button &amp; category tab corner radius (logical px, within 8-10px target).</summary>
    public const int ButtonCornerRadiusPx = 10;

    /// <summary>Prominent action button corner radius (e.g. red Stop-All button, within 8-10px target).</summary>
    public const int ProminentButtonCornerRadiusPx = 10;

    /// <summary>Ribbon action &amp; check item pill corner radius (logical px).</summary>
    public const int RibbonItemCornerRadiusPx = 9;

    /// <summary>XtraTabControl page tab header corner radius (logical px).</summary>
    public const int TabCornerRadiusPx = 9;

    /// <summary>Compact inline editor &amp; grid action button corner radius (logical px).</summary>
    public const int InlineButtonCornerRadiusPx = 7;

    /// <summary>Compact color swatch button corner radius.</summary>
    public const int SwatchCornerRadiusPx = 7;

    /// <summary>Status pill &amp; legend badge corner radius.</summary>
    public const int PillCornerRadiusPx = 10;

    /// <summary>
    /// Converts a 96-DPI logical pixel measurement into physical device pixels for the given monitor DPI.
    /// </summary>
    public static int ScaleLogicalPx(int logicalPx, int deviceDpi)
    {
        if (logicalPx <= 0)
        {
            return 0;
        }

        var effectiveDpi = deviceDpi > 0 ? deviceDpi : BaseDpi;
        return Math.Max(1, (int)Math.Round(logicalPx * (effectiveDpi / (double)BaseDpi)));
    }

    /// <summary>
    /// Clamps a physical corner radius so arcs never exceed half the control's shortest side.
    /// </summary>
    public static int ClampCornerRadius(int radiusPx, int widthPx, int heightPx)
    {
        if (radiusPx <= 0 || widthPx <= 2 || heightPx <= 2)
        {
            return 0;
        }

        var maxRadius = Math.Min(widthPx, heightPx) / 2;
        return Math.Clamp(radiusPx, 1, Math.Max(1, maxRadius));
    }
}
