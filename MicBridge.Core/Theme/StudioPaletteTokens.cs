using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using MicBridge.Core.Enums;

namespace MicBridge.Core.Theme;

/// <summary>
/// Represents one of the universally clear preset accent colors available across Android and PC.
/// </summary>
public sealed record AccentPreset(string Key, string DisplayName, string Hex);

/// <summary>
/// Immutable design-system color palette matching Android <c>StudioPalette.kt</c> verbatim
/// for both Obsidian Emerald Dark and low-glare matte Soft Cream Light themes.
/// </summary>
public sealed record StudioPalette
{
    public StudioThemeMode Mode { get; init; }
    public string Name { get; init; } = string.Empty;

    public string BackgroundHex { get; init; } = string.Empty;
    public string SurfaceHex { get; init; } = string.Empty;
    public string Surface2Hex { get; init; } = string.Empty;
    public string Surface3Hex { get; init; } = string.Empty;
    public string BorderHex { get; init; } = string.Empty;
    public string BorderStrongHex { get; init; } = string.Empty;
    public string TextHex { get; init; } = string.Empty;
    public string SecondaryHex { get; init; } = string.Empty;
    public string MutedHex { get; init; } = string.Empty;
    public string AccentHex { get; init; } = string.Empty;
    public string AmberHex { get; init; } = string.Empty;
    public string DangerHex { get; init; } = string.Empty;

    public Color Background => StudioPaletteTokens.ParseHex(BackgroundHex);
    public Color Surface => StudioPaletteTokens.ParseHex(SurfaceHex);
    public Color Surface2 => StudioPaletteTokens.ParseHex(Surface2Hex);
    public Color Surface3 => StudioPaletteTokens.ParseHex(Surface3Hex);
    public Color Border => StudioPaletteTokens.ParseHex(BorderHex);
    public Color BorderStrong => StudioPaletteTokens.ParseHex(BorderStrongHex);
    public Color Text => StudioPaletteTokens.ParseHex(TextHex);
    public Color Secondary => StudioPaletteTokens.ParseHex(SecondaryHex);
    public Color Muted => StudioPaletteTokens.ParseHex(MutedHex);
    public Color Accent => StudioPaletteTokens.ParseHex(AccentHex);
    public Color Amber => StudioPaletteTokens.ParseHex(AmberHex);
    public Color Danger => StudioPaletteTokens.ParseHex(DangerHex);

    /// <summary>
    /// Returns a subtle accent tint blended over <see cref="Surface2"/> for active pads and badges.
    /// </summary>
    public Color AccentSurfaceTint(double alpha = 0.16) =>
        StudioPaletteTokens.Blend(Accent, Surface2, alpha);
}

/// <summary>
/// Canonical color token definitions, everyday preset accents, and WCAG contrast utilities
/// shared across the studio.
/// </summary>
public static class StudioPaletteTokens
{
    public const string DefaultAccentHex = "#10B981";

    /// <summary>
    /// Six universally clear everyday preset accent colors matching the Android companion app verbatim.
    /// </summary>
    public static IReadOnlyList<AccentPreset> PresetAccents { get; } = new[]
    {
        new AccentPreset("green", "Yeşil", "#10B981"),
        new AccentPreset("blue", "Mavi", "#2563EB"),
        new AccentPreset("teal", "Turkuaz", "#0D9488"),
        new AccentPreset("purple", "Mor", "#7C3AED"),
        new AccentPreset("orange", "Turuncu", "#D97706"),
        new AccentPreset("red", "Kırmızı", "#DC2626")
    };

    /// <summary>Obsidian Emerald Dark Theme — exact match to Android StudioPalette.kt.</summary>
    public static StudioPalette Dark { get; } = new()
    {
        Mode = StudioThemeMode.Dark,
        Name = "Obsidian Koyu",
        BackgroundHex = "#09090B",
        SurfaceHex = "#111114",
        Surface2Hex = "#18181C",
        Surface3Hex = "#202026",
        BorderHex = "#26262C",
        BorderStrongHex = "#383842",
        TextHex = "#F4F4F6",
        SecondaryHex = "#A1A1AA",
        MutedHex = "#71717A",
        AccentHex = "#10B981",
        AmberHex = "#F59E0B",
        DangerHex = "#EF4444"
    };

    /// <summary>
    /// Low-glare matte Soft Cream / Warm Oat Light Theme — zero stark white surfaces,
    /// matching Android StudioPalette.kt verbatim.
    /// </summary>
    public static StudioPalette WarmCream { get; } = new()
    {
        Mode = StudioThemeMode.WarmCream,
        Name = "Yumuşak Krem",
        BackgroundHex = "#DFD9CE",
        SurfaceHex = "#EAE5DC",
        Surface2Hex = "#D5CEC1",
        Surface3Hex = "#C9C1B2",
        BorderHex = "#BFB7A8",
        BorderStrongHex = "#A89F8F",
        TextHex = "#23211D",
        SecondaryHex = "#555048",
        MutedHex = "#736D63",
        AccentHex = "#065F46",
        AmberHex = "#B45309",
        DangerHex = "#C53030"
    };

    public static StudioPalette GetPalette(StudioThemeMode mode) => GetPalette(mode, systemPrefersDark: true);

    /// <summary>
    /// Resolves <see cref="StudioThemeMode.System"/> against the host OS dark/light preference
    /// and returns the concrete <see cref="StudioThemeMode.Dark"/> or <see cref="StudioThemeMode.WarmCream"/> mode.
    /// </summary>
    public static StudioThemeMode ResolveThemeMode(StudioThemeMode mode, bool systemPrefersDark) => mode switch
    {
        StudioThemeMode.Dark => StudioThemeMode.Dark,
        StudioThemeMode.WarmCream => StudioThemeMode.WarmCream,
        StudioThemeMode.System => systemPrefersDark ? StudioThemeMode.Dark : StudioThemeMode.WarmCream,
        _ => StudioThemeMode.Dark
    };

    public static StudioPalette GetPalette(StudioThemeMode mode, bool systemPrefersDark) =>
        ResolveThemeMode(mode, systemPrefersDark) == StudioThemeMode.WarmCream ? WarmCream : Dark;

    /// <summary>
    /// Finds the matching everyday <see cref="AccentPreset"/> for <paramref name="hex"/>
    /// (normalizing opaque RGB), or returns <c>null</c> when the color is custom or invalid.
    /// Matches Android <c>StudioPalette.presetFor</c>.
    /// </summary>
    public static AccentPreset? PresetFor(string? hex)
    {
        if (!TryNormalizeOpaqueHex(hex, out var normalized))
        {
            return null;
        }

        for (var i = 0; i < PresetAccents.Count; i++)
        {
            if (string.Equals(PresetAccents[i].Hex, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return PresetAccents[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Attempts to parse a #RRGGBB or #AARRGGBB hex string and normalize it to an opaque
    /// uppercase <c>#RRGGBB</c> string so stored custom colors can never make surfaces transparent.
    /// </summary>
    public static bool TryNormalizeOpaqueHex(string? hex, out string normalizedHex)
    {
        normalizedHex = DefaultAccentHex;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        try
        {
            var parsed = ParseHex(hex);
            normalizedHex = ToHex(parsed);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Normalizes <paramref name="hex"/> to an opaque <c>#RRGGBB</c> string, falling back
    /// to <see cref="DefaultAccentHex"/> when missing or malformed.
    /// </summary>
    public static string NormalizeOpaqueHex(string? hex) =>
        TryNormalizeOpaqueHex(hex, out var normalized) ? normalized : DefaultAccentHex;

    /// <summary>
    /// Returns a readable foreground color (dark tint of the accent or white) with at least 4.5:1
    /// contrast against <paramref name="accent"/>. Mirrors Android <c>StudioPalette.onAccent</c>.
    /// </summary>
    public static Color GetOnAccentColor(Color accent)
    {
        var opaque = Color.FromArgb(255, accent.R, accent.G, accent.B);
        var dark = Blend(opaque, Color.Black, 0.18);
        if (ContrastRatio(opaque, Color.Black) >= ContrastRatio(opaque, Color.White))
        {
            return ContrastRatio(opaque, dark) >= 4.5 ? dark : Color.Black;
        }

        return Color.White;
    }

    /// <summary>
    /// Parses a #RRGGBB or #AARRGGBB hex string into a <see cref="Color"/>.
    /// </summary>
    public static Color ParseHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new ArgumentException("Hex color string cannot be empty.", nameof(hex));
        }

        var span = hex.AsSpan().Trim();
        if (span.StartsWith("#"))
        {
            span = span[1..];
        }

        if (span.Length == 6)
        {
            var r = byte.Parse(span[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var g = byte.Parse(span.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var b = byte.Parse(span.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return Color.FromArgb(255, r, g, b);
        }

        if (span.Length == 8)
        {
            var a = byte.Parse(span[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var r = byte.Parse(span.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var g = byte.Parse(span.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var b = byte.Parse(span.Slice(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return Color.FromArgb(a, r, g, b);
        }

        throw new FormatException($"Invalid hex color '{hex}'. Expected #RRGGBB or #AARRGGBB.");
    }

    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>
    /// Alpha-blends <paramref name="foreground"/> onto <paramref name="background"/> using <paramref name="alpha"/> in [0, 1].
    /// </summary>
    public static Color Blend(Color foreground, Color background, double alpha)
    {
        var t = Math.Clamp(alpha, 0.0, 1.0);
        var inv = 1.0 - t;
        var r = (int)Math.Round(foreground.R * t + background.R * inv);
        var g = (int)Math.Round(foreground.G * t + background.G * inv);
        var b = (int)Math.Round(foreground.B * t + background.B * inv);
        return Color.FromArgb(255, Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
    }

    /// <summary>
    /// Computes WCAG 2.1 relative luminance for sRGB <paramref name="color"/>.
    /// </summary>
    public static double RelativeLuminance(Color color)
    {
        static double Linearize(byte channel)
        {
            var s = channel / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);
    }

    /// <summary>
    /// Computes WCAG 2.1 contrast ratio (1.0 .. 21.0) between two colors.
    /// </summary>
    public static double ContrastRatio(Color a, Color b)
    {
        var l1 = RelativeLuminance(a);
        var l2 = RelativeLuminance(b);
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>
    /// Adjusts a custom accent color toward black (on light surfaces) or white (on dark surfaces)
    /// until it meets <paramref name="minContrast"/> against <paramref name="background"/>.
    /// </summary>
    public static Color EnsureReadableAccent(Color accent, Color background, double minContrast = 4.5)
    {
        if (ContrastRatio(accent, background) >= minContrast)
        {
            return accent;
        }

        var target = RelativeLuminance(background) > 0.35 ? Color.Black : Color.White;
        const int steps = 40;
        for (var step = 1; step <= steps; step++)
        {
            var candidate = Blend(target, accent, step / (double)steps);
            if (ContrastRatio(candidate, background) >= minContrast)
            {
                return candidate;
            }
        }

        return target;
    }

    /// <summary>
    /// Adjusts <paramref name="accent"/> so it simultaneously satisfies <paramref name="minContrast"/>
    /// against both <see cref="StudioPalette.Surface"/> and <see cref="StudioPalette.Surface2"/>.
    /// </summary>
    public static Color EnsureReadableAccent(Color accent, StudioPalette palette, double minContrast = 4.5)
    {
        ArgumentNullException.ThrowIfNull(palette);

        var surface = palette.Surface;
        var surface2 = palette.Surface2;
        if (ContrastRatio(accent, surface) >= minContrast &&
            ContrastRatio(accent, surface2) >= minContrast)
        {
            return accent;
        }

        var isLight = palette.Mode == StudioThemeMode.WarmCream || RelativeLuminance(surface) > 0.35;
        var target = isLight ? Color.Black : Color.White;
        const int steps = 50;
        for (var step = 1; step <= steps; step++)
        {
            var candidate = Blend(target, accent, step / (double)steps);
            if (ContrastRatio(candidate, surface) >= minContrast &&
                ContrastRatio(candidate, surface2) >= minContrast)
            {
                return candidate;
            }
        }

        return target;
    }
}
