using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using MicBridge.Core.Enums;
using MicBridge.Core.Localization;

namespace MicBridge.Core.Theme;

/// <summary>
/// Persisted per-user studio preferences stored in <c>%LOCALAPPDATA%\MicBridgeStudio\studio-settings.json</c>.
/// Preserves theme mode, preset accent hex, UI display language, and microphone mute/unmute cue sound assignments across restarts.
/// </summary>
public sealed class StudioUserPreferences
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public StudioThemeMode ThemeMode { get; set; } = StudioThemeMode.Dark;

    public string AccentHex { get; set; } = StudioPaletteTokens.DefaultAccentHex;

    public string LanguageCode { get; set; } = StudioLanguages.DefaultCode;

    public int? MicUnmuteTrackId { get; set; }

    public int? MicMuteTrackId { get; set; }

    public static string GetDefaultFilePath()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MicBridgeStudio");
        return Path.Combine(root, "studio-settings.json");
    }

    public static StudioUserPreferences Load(string? filePath = null)
    {
        var path = string.IsNullOrWhiteSpace(filePath) ? GetDefaultFilePath() : filePath;
        try
        {
            if (!File.Exists(path))
            {
                return new StudioUserPreferences();
            }

            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<StudioUserPreferences>(json, JsonOptions);
            if (parsed is null)
            {
                return new StudioUserPreferences();
            }

            if (!Enum.IsDefined(typeof(StudioThemeMode), parsed.ThemeMode))
            {
                parsed.ThemeMode = StudioThemeMode.Dark;
            }

            parsed.AccentHex = StudioPaletteTokens.NormalizeOpaqueHex(parsed.AccentHex);
            parsed.LanguageCode = StudioLanguages.NormalizeCode(parsed.LanguageCode);

            return parsed;
        }
        catch
        {
            return new StudioUserPreferences();
        }
    }

    /// <summary>
    /// Resets appearance preferences to the shared Android/Desktop defaults
    /// (<see cref="StudioThemeMode.Dark"/> and green <see cref="StudioPaletteTokens.DefaultAccentHex"/>),
    /// preserving non-appearance preferences such as microphone cue tracks.
    /// </summary>
    public void ResetAppearanceToDefaults()
    {
        ThemeMode = StudioThemeMode.Dark;
        AccentHex = StudioPaletteTokens.DefaultAccentHex;
    }

    public static void Save(StudioUserPreferences preferences, string? filePath = null)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        if (!Enum.IsDefined(typeof(StudioThemeMode), preferences.ThemeMode))
        {
            preferences.ThemeMode = StudioThemeMode.Dark;
        }

        preferences.AccentHex = StudioPaletteTokens.NormalizeOpaqueHex(preferences.AccentHex);
        preferences.LanguageCode = StudioLanguages.NormalizeCode(preferences.LanguageCode);

        var path = string.IsNullOrWhiteSpace(filePath) ? GetDefaultFilePath() : filePath;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(preferences, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch
        {
            // Never crash UI on non-critical preference persistence error.
        }
    }
}
