using System;
using System.Collections.Generic;

namespace MicBridge.Core.Localization;

/// <summary>
/// Represents a supported MicBridge Studio display language synchronized with the Second Core 20-language catalog.
/// </summary>
public sealed record StudioLanguage(string Code, string NativeName, bool IsRtl = false);

/// <summary>
/// Canonical 20-language catalog and locale-code normalization rules shared across desktop preferences and UI.
/// </summary>
public static class StudioLanguages
{
    public const string DefaultCode = "tr";

    /// <summary>
    /// Exact 20-language catalog synchronized with the Second Core catalog order.
    /// </summary>
    public static IReadOnlyList<StudioLanguage> All { get; } = new[]
    {
        new StudioLanguage("en", "English"),
        new StudioLanguage("tr", "Türkçe"),
        new StudioLanguage("ar", "العربية", IsRtl: true),
        new StudioLanguage("de", "Deutsch"),
        new StudioLanguage("es", "Español"),
        new StudioLanguage("fil", "Filipino"),
        new StudioLanguage("fr", "Français"),
        new StudioLanguage("hi", "हिन्दी"),
        new StudioLanguage("id", "Bahasa Indonesia"),
        new StudioLanguage("it", "Italiano"),
        new StudioLanguage("ja", "日本語"),
        new StudioLanguage("ko", "한국어"),
        new StudioLanguage("nl", "Nederlands"),
        new StudioLanguage("pl", "Polski"),
        new StudioLanguage("pt-br", "Português (Brasil)"),
        new StudioLanguage("ru", "Русский"),
        new StudioLanguage("th", "ไทย"),
        new StudioLanguage("uk", "Українська"),
        new StudioLanguage("vi", "Tiếng Việt"),
        new StudioLanguage("zh-hant", "繁體中文")
    };

    private static readonly Dictionary<string, StudioLanguage> ByCode = BuildLookup();

    private static Dictionary<string, StudioLanguage> BuildLookup()
    {
        var map = new Dictionary<string, StudioLanguage>(All.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var lang in All)
        {
            map[lang.Code] = lang;
        }

        return map;
    }

    /// <summary>
    /// Case-insensitively normalizes a language tag to a canonical catalog code, mapping legacy/regional aliases
    /// (<c>in</c> -&gt; <c>id</c>, <c>pt_br</c> -&gt; <c>pt-br</c>, <c>zh-tw</c>/<c>zh_hant</c> -&gt; <c>zh-hant</c>)
    /// and falling back to <see cref="DefaultCode"/> (<c>tr</c>) when null or unrecognized.
    /// </summary>
    public static string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return DefaultCode;
        }

        var normalized = code.Trim().ToLowerInvariant().Replace('_', '-');

        var mapped = normalized switch
        {
            "in" or "in-id" or "id-id" => "id",
            "pt-br" => "pt-br",
            "zh-tw" or "zh-hk" or "zh-mo" or "zh-hant" or "zh-hant-tw" or "zh-hant-hk" or "zh-hant-mo" => "zh-hant",
            "tl" or "tl-ph" or "fil-ph" => "fil",
            _ => normalized
        };

        if (ByCode.TryGetValue(mapped, out var exact))
        {
            return exact.Code;
        }

        return DefaultCode;
    }

    /// <summary>
    /// Resolves <paramref name="code"/> to its canonical <see cref="StudioLanguage"/> entry (defaulting to Turkish).
    /// </summary>
    public static StudioLanguage Find(string? code)
    {
        var normalized = NormalizeCode(code);
        return ByCode[normalized];
    }
}
