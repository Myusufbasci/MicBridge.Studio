using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using MicBridge.Core.Enums;
using MicBridge.Core.Localization;
using MicBridge.Core.Theme;

namespace MicBridge.UI.Localization;

/// <summary>
/// External UTF-8 JSON localization engine loading <c>Locales/{code}.json</c> from
/// <see cref="AppContext.BaseDirectory"/> with graceful fallback chain:
/// active language -&gt; <c>tr</c> -&gt; <c>en</c> -&gt; key.
/// </summary>
public static class StudioLocalizationManager
{
    private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> LocaleCache =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly object SyncLock = new();
    private static StudioLanguage _currentLanguage = StudioLanguages.Find(StudioLanguages.DefaultCode);
    private static IReadOnlyDictionary<string, string> _activeStrings = LoadLocale(StudioLanguages.DefaultCode);
    private static IReadOnlyDictionary<string, string> _turkishFallback = LoadLocale("tr");
    private static IReadOnlyDictionary<string, string> _englishFallback = LoadLocale("en");

    public static StudioLanguage CurrentLanguage
    {
        get
        {
            lock (SyncLock)
            {
                return _currentLanguage;
            }
        }
    }

    public static string CurrentCode => CurrentLanguage.Code;

    public static bool IsRtl => CurrentLanguage.IsRtl;

    public static event Action<StudioLanguage>? LanguageChanged;

    public static void ApplyLanguage(string? code)
    {
        var resolved = StudioLanguages.Find(code);
        var loaded = LoadLocale(resolved.Code);

        lock (SyncLock)
        {
            _currentLanguage = resolved;
            _activeStrings = loaded;
            if (_turkishFallback.Count == 0)
            {
                _turkishFallback = LoadLocale("tr");
            }

            if (_englishFallback.Count == 0)
            {
                _englishFallback = LoadLocale("en");
            }
        }

        LanguageChanged?.Invoke(resolved);
    }

    /// <summary>
    /// Looks up a localized string by <paramref name="key"/> with fallback chain:
    /// active language -&gt; <c>tr</c> -&gt; <c>en</c> -&gt; <paramref name="key"/>.
    /// </summary>
    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        IReadOnlyDictionary<string, string> active;
        IReadOnlyDictionary<string, string> tr;
        IReadOnlyDictionary<string, string> en;
        lock (SyncLock)
        {
            active = _activeStrings;
            tr = _turkishFallback;
            en = _englishFallback;
        }

        if (active.TryGetValue(key, out var val) && !string.IsNullOrEmpty(val))
        {
            return val;
        }

        if (tr.TryGetValue(key, out var trVal) && !string.IsNullOrEmpty(trVal))
        {
            return trVal;
        }

        if (en.TryGetValue(key, out var enVal) && !string.IsNullOrEmpty(enVal))
        {
            return enVal;
        }

        return key;
    }

    /// <summary>
    /// Looks up a localized format template and applies <see cref="string.Format(IFormatProvider?, string, object?[])"/>.
    /// </summary>
    public static string Format(string key, params object[] args)
    {
        var template = T(key);
        if (args is null || args.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    /// <summary>
    /// Escapes <c>&amp;</c> as <c>&amp;&amp;</c> so WinForms / DevExpress mnemonic-parsing controls
    /// render literal ampersands instead of shortcut underlines.
    /// </summary>
    public static string EscapeMnemonic(string? text) =>
        string.IsNullOrEmpty(text) ? string.Empty : text.Replace("&", "&&");

    /// <summary>
    /// Mnemonic-escaped version of <see cref="T"/> for Ribbon items, buttons, tabs, and labels.
    /// </summary>
    public static string TM(string key) => EscapeMnemonic(T(key));

    /// <summary>
    /// Mnemonic-escaped version of <see cref="Format"/> for Ribbon items, buttons, tabs, and labels.
    /// </summary>
    public static string FormatM(string key, params object[] args) => EscapeMnemonic(Format(key, args));

    /// <summary>
    /// Resolves the localized display name for one of the 6 studio preset accents.
    /// </summary>
    public static string AccentName(AccentPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        var key = $"accent.{preset.Key}";
        var resolved = T(key);
        return string.Equals(resolved, key, StringComparison.Ordinal) ? preset.DisplayName : resolved;
    }

    /// <summary>
    /// Resolves the localized display name for a <see cref="StudioThemeMode"/>.
    /// </summary>
    public static string ThemeName(StudioThemeMode mode) => mode switch
    {
        StudioThemeMode.System => T("theme.system"),
        StudioThemeMode.WarmCream => T("theme.cream"),
        _ => T("theme.dark")
    };

    private static IReadOnlyDictionary<string, string> LoadLocale(string code)
    {
        return LocaleCache.GetOrAdd(code, static normalizedCode =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Locales", $"{normalizedCode}.json");
            if (!File.Exists(path))
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            try
            {
                var json = File.ReadAllText(path);
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (parsed is null)
                {
                    return new Dictionary<string, string>(StringComparer.Ordinal);
                }

                return new Dictionary<string, string>(parsed, StringComparer.Ordinal);
            }
            catch
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        });
    }
}
