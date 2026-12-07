using System;
using System.IO;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Theme;
using Xunit;

namespace MicBridge.Tests;

public class CoreSmokeTests
{
    [Fact]
    public void SoundboardSlot_Validates_SlotRange_Volume_And_MobileFavoriteRank()
    {
        var slot = new SoundboardSlot
        {
            SlotNumber = 1,
            HotkeyChord = "F1",
            Volume = 0.85f,
            MobileFavoriteRank = 1
        };

        Assert.Equal(MobileFavoriteShape.Triangle, slot.MobileFavoriteShape);
        Assert.Throws<EntityValidationException>(() => slot.SlotNumber = 13);
        Assert.Throws<EntityValidationException>(() => slot.SlotNumber = 0);
        Assert.Throws<InvalidAudioVolumeException>(() => slot.Volume = 1.2f);
        Assert.Throws<EntityValidationException>(() => slot.MobileFavoriteRank = 4);
    }

    [Fact]
    public void StudioPaletteTokens_Expose_Exact_Dark_And_LowGlare_SoftCream_Tokens()
    {
        Assert.Equal("#09090B", StudioPaletteTokens.Dark.BackgroundHex);
        Assert.Equal("#111114", StudioPaletteTokens.Dark.SurfaceHex);
        Assert.Equal("#10B981", StudioPaletteTokens.Dark.AccentHex);

        Assert.Equal("#DFD9CE", StudioPaletteTokens.WarmCream.BackgroundHex);
        Assert.Equal("#EAE5DC", StudioPaletteTokens.WarmCream.SurfaceHex);
        Assert.Equal("#D5CEC1", StudioPaletteTokens.WarmCream.Surface2Hex);
        Assert.Equal("#C9C1B2", StudioPaletteTokens.WarmCream.Surface3Hex);
        Assert.Equal("#BFB7A8", StudioPaletteTokens.WarmCream.BorderHex);
        Assert.Equal("#A89F8F", StudioPaletteTokens.WarmCream.BorderStrongHex);
        Assert.Equal("#23211D", StudioPaletteTokens.WarmCream.TextHex);
        Assert.Equal("#555048", StudioPaletteTokens.WarmCream.SecondaryHex);
        Assert.Equal("#736D63", StudioPaletteTokens.WarmCream.MutedHex);
        Assert.Equal("#B45309", StudioPaletteTokens.WarmCream.AmberHex);
        Assert.Equal("#C53030", StudioPaletteTokens.WarmCream.DangerHex);

        var darkTextContrast = StudioPaletteTokens.ContrastRatio(
            StudioPaletteTokens.Dark.Text,
            StudioPaletteTokens.Dark.Background);
        var creamTextContrast = StudioPaletteTokens.ContrastRatio(
            StudioPaletteTokens.WarmCream.Text,
            StudioPaletteTokens.WarmCream.Background);

        Assert.True(darkTextContrast >= 12.0);
        Assert.True(creamTextContrast >= 10.0);
    }

    [Fact]
    public void PresetAccents_Have_Six_Everyday_Colors_Meeting_Wcag_Contrast_In_Both_Themes()
    {
        Assert.Equal(6, StudioPaletteTokens.PresetAccents.Count);
        Assert.Equal("Yeşil", StudioPaletteTokens.PresetAccents[0].DisplayName);
        Assert.Equal("#10B981", StudioPaletteTokens.PresetAccents[0].Hex);
        Assert.Equal("Mavi", StudioPaletteTokens.PresetAccents[1].DisplayName);
        Assert.Equal("#2563EB", StudioPaletteTokens.PresetAccents[1].Hex);
        Assert.Equal("Turkuaz", StudioPaletteTokens.PresetAccents[2].DisplayName);
        Assert.Equal("#0D9488", StudioPaletteTokens.PresetAccents[2].Hex);
        Assert.Equal("Mor", StudioPaletteTokens.PresetAccents[3].DisplayName);
        Assert.Equal("#7C3AED", StudioPaletteTokens.PresetAccents[3].Hex);
        Assert.Equal("Turuncu", StudioPaletteTokens.PresetAccents[4].DisplayName);
        Assert.Equal("#D97706", StudioPaletteTokens.PresetAccents[4].Hex);
        Assert.Equal("Kırmızı", StudioPaletteTokens.PresetAccents[5].DisplayName);
        Assert.Equal("#DC2626", StudioPaletteTokens.PresetAccents[5].Hex);

        foreach (var preset in StudioPaletteTokens.PresetAccents)
        {
            var rawColor = StudioPaletteTokens.ParseHex(preset.Hex);

            foreach (var palette in new[] { StudioPaletteTokens.Dark, StudioPaletteTokens.WarmCream })
            {
                var readable = StudioPaletteTokens.EnsureReadableAccent(rawColor, palette, 4.5);
                var contrastOnSurface = StudioPaletteTokens.ContrastRatio(readable, palette.Surface);
                var contrastOnSurface2 = StudioPaletteTokens.ContrastRatio(readable, palette.Surface2);

                Assert.True(
                    contrastOnSurface >= 4.5,
                    $"Accent {preset.Key} ({preset.Hex}) -> {StudioPaletteTokens.ToHex(readable)} contrast on {palette.Mode}.Surface was {contrastOnSurface:F2}");
                Assert.True(
                    contrastOnSurface2 >= 4.5,
                    $"Accent {preset.Key} ({preset.Hex}) -> {StudioPaletteTokens.ToHex(readable)} contrast on {palette.Mode}.Surface2 was {contrastOnSurface2:F2}");
            }
        }
    }

    [Fact]
    public void StudioUserPreferences_RoundTrips_Theme_Accent_And_MicCueTracks()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"micbridge-prefs-{Guid.NewGuid():N}.json");
        try
        {
            var missing = StudioUserPreferences.Load(tempFile);
            Assert.Equal(StudioThemeMode.Dark, missing.ThemeMode);
            Assert.Equal(StudioPaletteTokens.DefaultAccentHex, missing.AccentHex);
            Assert.Null(missing.MicUnmuteTrackId);
            Assert.Null(missing.MicMuteTrackId);

            var saved = new StudioUserPreferences
            {
                ThemeMode = StudioThemeMode.WarmCream,
                AccentHex = "#2563EB",
                MicUnmuteTrackId = 4,
                MicMuteTrackId = 7
            };
            StudioUserPreferences.Save(saved, tempFile);

            var loaded = StudioUserPreferences.Load(tempFile);
            Assert.Equal(StudioThemeMode.WarmCream, loaded.ThemeMode);
            Assert.Equal("#2563EB", loaded.AccentHex);
            Assert.Equal(4, loaded.MicUnmuteTrackId);
            Assert.Equal(7, loaded.MicMuteTrackId);

            // System theme mode + custom accent color round-trip and reset-to-defaults behavior
            saved.ThemeMode = StudioThemeMode.System;
            saved.AccentHex = "#00123456"; // translucent alpha must normalize to opaque #123456
            StudioUserPreferences.Save(saved, tempFile);

            var loadedSystem = StudioUserPreferences.Load(tempFile);
            Assert.Equal(StudioThemeMode.System, loadedSystem.ThemeMode);
            Assert.Equal("#123456", loadedSystem.AccentHex);
            Assert.Null(StudioPaletteTokens.PresetFor(loadedSystem.AccentHex));

            loadedSystem.ResetAppearanceToDefaults();
            Assert.Equal(StudioThemeMode.Dark, loadedSystem.ThemeMode);
            Assert.Equal(StudioPaletteTokens.DefaultAccentHex, loadedSystem.AccentHex);
            Assert.Equal(4, loadedSystem.MicUnmuteTrackId);
            Assert.Equal(7, loadedSystem.MicMuteTrackId);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void SystemThemeResolution_CustomAccents_And_OnAccentContrast_MatchAndroidParity()
    {
        // System mode resolves dynamically to Dark or WarmCream based on OS preference
        Assert.Equal(StudioThemeMode.Dark, StudioPaletteTokens.ResolveThemeMode(StudioThemeMode.System, systemPrefersDark: true));
        Assert.Equal(StudioThemeMode.WarmCream, StudioPaletteTokens.ResolveThemeMode(StudioThemeMode.System, systemPrefersDark: false));
        Assert.Equal(StudioThemeMode.Dark, StudioPaletteTokens.ResolveThemeMode(StudioThemeMode.Dark, systemPrefersDark: false));
        Assert.Equal(StudioThemeMode.WarmCream, StudioPaletteTokens.ResolveThemeMode(StudioThemeMode.WarmCream, systemPrefersDark: true));

        Assert.Equal(StudioPaletteTokens.Dark, StudioPaletteTokens.GetPalette(StudioThemeMode.System, systemPrefersDark: true));
        Assert.Equal(StudioPaletteTokens.WarmCream, StudioPaletteTokens.GetPalette(StudioThemeMode.System, systemPrefersDark: false));

        // Preset lookup matches opaque presets and returns null for custom or invalid hex
        Assert.Equal("green", StudioPaletteTokens.PresetFor("#10b981")?.Key);
        Assert.Equal("blue", StudioPaletteTokens.PresetFor("#802563EB")?.Key);
        Assert.Null(StudioPaletteTokens.PresetFor("#EC4899"));
        Assert.Null(StudioPaletteTokens.PresetFor("not-a-color"));

        // Opaque normalization prevents transparent surfaces and falls back to green default
        Assert.Equal("#123456", StudioPaletteTokens.NormalizeOpaqueHex("#00123456"));
        Assert.Equal(StudioPaletteTokens.DefaultAccentHex, StudioPaletteTokens.NormalizeOpaqueHex("invalid"));
        Assert.Equal(StudioPaletteTokens.DefaultAccentHex, StudioPaletteTokens.NormalizeOpaqueHex(null));

        // Custom accents (including extreme black, white, bright amber) meet >= 4.5:1 foreground & surface contrast
        var customAccents = new[] { "#10B981", "#F5AD63", "#000000", "#FFFFFF", "#2266CC", "#EC4899" };
        foreach (var hex in customAccents)
        {
            var raw = StudioPaletteTokens.ParseHex(hex);
            var onAccent = StudioPaletteTokens.GetOnAccentColor(raw);
            Assert.True(
                StudioPaletteTokens.ContrastRatio(raw, onAccent) >= 4.5,
                $"OnAccent contrast failed for {hex}");

            foreach (var palette in new[] { StudioPaletteTokens.Dark, StudioPaletteTokens.WarmCream })
            {
                var readable = StudioPaletteTokens.EnsureReadableAccent(raw, palette, 4.5);
                Assert.True(StudioPaletteTokens.ContrastRatio(readable, palette.Surface) >= 4.5);
                Assert.True(StudioPaletteTokens.ContrastRatio(readable, palette.Surface2) >= 4.5);
            }
        }
    }

    [Fact]
    public void StudioShapeTokens_Enforce_Polished_CornerRadii_And_DpiScaling()
    {
        // Target ranges: 12-16 logical px pad corners, 8-10 logical px button corners
        Assert.InRange(StudioShapeTokens.PadCornerRadiusPx, 12, 16);
        Assert.InRange(StudioShapeTokens.ButtonCornerRadiusPx, 8, 10);
        Assert.InRange(StudioShapeTokens.ProminentButtonCornerRadiusPx, 8, 10);
        Assert.InRange(StudioShapeTokens.CardCornerRadiusPx, 10, 14);
        Assert.InRange(StudioShapeTokens.RibbonItemCornerRadiusPx, 6, 10);
        Assert.InRange(StudioShapeTokens.TabCornerRadiusPx, 8, 10);
        Assert.InRange(StudioShapeTokens.InlineButtonCornerRadiusPx, 6, 9);
        Assert.InRange(StudioShapeTokens.SwatchCornerRadiusPx, 6, 8);
        Assert.InRange(StudioShapeTokens.PillCornerRadiusPx, 8, 12);

        // Accent strip stays strictly inside pad corner curve and pill-rounded
        Assert.True(StudioShapeTokens.PadStripHorizontalInsetPx >= StudioShapeTokens.PadCornerRadiusPx);
        Assert.True(StudioShapeTokens.PadStripCornerRadiusPx > 0);
        Assert.True(StudioShapeTokens.PadStripCornerRadiusPx * 2 <= StudioShapeTokens.PadStripHeightPx);

        // DPI scaling accuracy across 100%, 125%, 150%, 200%, and invalid DPI fallback
        Assert.Equal(14, StudioShapeTokens.ScaleLogicalPx(14, 96));
        Assert.Equal(18, StudioShapeTokens.ScaleLogicalPx(14, 120));
        Assert.Equal(21, StudioShapeTokens.ScaleLogicalPx(14, 144));
        Assert.Equal(28, StudioShapeTokens.ScaleLogicalPx(14, 192));
        Assert.Equal(9, StudioShapeTokens.ScaleLogicalPx(9, 0));

        // Clamping prevents inverted arcs on compact controls (e.g. swatches / pills)
        Assert.Equal(11, StudioShapeTokens.ClampCornerRadius(20, 26, 22));
        Assert.Equal(9, StudioShapeTokens.ClampCornerRadius(9, 120, 32));
        Assert.Equal(0, StudioShapeTokens.ClampCornerRadius(0, 120, 32));
    }
}
