using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MicBridge.Core.Localization;
using MicBridge.Core.Theme;
using Xunit;

namespace MicBridge.Tests;

public class LocalizationTests
{
    private static readonly Regex PlaceholderRegex = new(@"\{\d+\}", RegexOptions.Compiled);

    private static readonly (string Code, string NativeName, bool IsRtl)[] ExpectedCatalog =
    {
        ("en", "English", false),
        ("tr", "Türkçe", false),
        ("ar", "العربية", true),
        ("de", "Deutsch", false),
        ("es", "Español", false),
        ("fil", "Filipino", false),
        ("fr", "Français", false),
        ("hi", "हिन्दी", false),
        ("id", "Bahasa Indonesia", false),
        ("it", "Italiano", false),
        ("ja", "日本語", false),
        ("ko", "한국어", false),
        ("nl", "Nederlands", false),
        ("pl", "Polski", false),
        ("pt-br", "Português (Brasil)", false),
        ("ru", "Русский", false),
        ("th", "ไทย", false),
        ("uk", "Українська", false),
        ("vi", "Tiếng Việt", false),
        ("zh-hant", "繁體中文", false)
    };

    [Fact]
    public void StudioLanguages_Catalog_Matches_Exact_20_SecondCore_Languages()
    {
        Assert.Equal(20, StudioLanguages.All.Count);

        for (var i = 0; i < ExpectedCatalog.Length; i++)
        {
            var expected = ExpectedCatalog[i];
            var actual = StudioLanguages.All[i];
            Assert.Equal(expected.Code, actual.Code);
            Assert.Equal(expected.NativeName, actual.NativeName);
            Assert.Equal(expected.IsRtl, actual.IsRtl);
        }

        Assert.Equal("tr", StudioLanguages.DefaultCode);
        Assert.Single(StudioLanguages.All, l => l.IsRtl);
        Assert.True(StudioLanguages.Find("ar").IsRtl);
        Assert.False(StudioLanguages.Find("en").IsRtl);
    }

    [Theory]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData("tr", "tr")]
    [InlineData("ar", "ar")]
    [InlineData("in", "id")]
    [InlineData("IN", "id")]
    [InlineData("pt_BR", "pt-br")]
    [InlineData("PT-BR", "pt-br")]
    [InlineData("zh-tw", "zh-hant")]
    [InlineData("zh_TW", "zh-hant")]
    [InlineData("zh_Hant", "zh-hant")]
    [InlineData("ZH-HANT", "zh-hant")]
    [InlineData("  ja  ", "ja")]
    [InlineData(null, "tr")]
    [InlineData("", "tr")]
    [InlineData("   ", "tr")]
    [InlineData("xx-invalid", "tr")]
    public void StudioLanguages_NormalizeCode_Handles_Aliases_Case_And_Fallback(string? input, string expected)
    {
        Assert.Equal(expected, StudioLanguages.NormalizeCode(input));
        Assert.Equal(expected, StudioLanguages.Find(input).Code);
    }

    [Fact]
    public void All_20_Locale_Json_Files_Exist_Parse_Strict_Utf8_And_Have_Exact_Key_And_Placeholder_Parity()
    {
        var localesDir = LocateLocalesDirectory();
        var jsonFiles = Directory.GetFiles(localesDir, "*.json", SearchOption.TopDirectoryOnly)
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToArray();

        var expectedCodesSorted = StudioLanguages.All
            .Select(l => l.Code)
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedCodesSorted, jsonFiles);

        var parsedLocales = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        foreach (var lang in StudioLanguages.All)
        {
            var path = Path.Combine(localesDir, $"{lang.Code}.json");
            Assert.True(File.Exists(path), $"Missing locale file: {path}");

            var bytes = File.ReadAllBytes(path);
            var text = strictUtf8.GetString(bytes);

            using var doc = JsonDocument.Parse(text, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
            Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);

            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                Assert.True(map.TryAdd(prop.Name, prop.Value.GetString() ?? string.Empty), $"Duplicate key '{prop.Name}' in {lang.Code}.json");
                Assert.Equal(JsonValueKind.String, prop.Value.ValueKind);
                Assert.False(string.IsNullOrWhiteSpace(map[prop.Name]), $"Empty value for '{prop.Name}' in {lang.Code}.json");
            }

            parsedLocales[lang.Code] = map;
        }

        var baseline = parsedLocales["en"];
        Assert.True(baseline.Count >= 100, $"Expected comprehensive UI key set, found {baseline.Count}.");

        var baselineKeys = baseline.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var baselinePlaceholders = baseline.ToDictionary(
            kvp => kvp.Key,
            kvp => ExtractPlaceholders(kvp.Value),
            StringComparer.Ordinal);

        foreach (var (code, table) in parsedLocales)
        {
            var keys = table.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Assert.Equal(baselineKeys, keys);

            foreach (var (key, value) in table)
            {
                var actualPlaceholders = ExtractPlaceholders(value);
                Assert.True(
                    baselinePlaceholders[key].SequenceEqual(actualPlaceholders),
                    $"Placeholder mismatch in {code}.json for key '{key}': expected [{string.Join(", ", baselinePlaceholders[key])}] got [{string.Join(", ", actualPlaceholders)}]");
            }
        }
    }

    [Fact]
    public void StudioUserPreferences_RoundTrips_And_Normalizes_LanguageCode()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"micbridge-lang-prefs-{Guid.NewGuid():N}.json");
        try
        {
            var fresh = StudioUserPreferences.Load(tempFile);
            Assert.Equal("tr", fresh.LanguageCode);

            fresh.LanguageCode = "pt_BR";
            StudioUserPreferences.Save(fresh, tempFile);

            var loadedPtBr = StudioUserPreferences.Load(tempFile);
            Assert.Equal("pt-br", loadedPtBr.LanguageCode);

            loadedPtBr.LanguageCode = "ar";
            StudioUserPreferences.Save(loadedPtBr, tempFile);

            var loadedAr = StudioUserPreferences.Load(tempFile);
            Assert.Equal("ar", loadedAr.LanguageCode);

            // Resetting appearance must preserve selected language.
            loadedAr.ResetAppearanceToDefaults();
            Assert.Equal("ar", loadedAr.LanguageCode);

            // Unknown or alias values written externally normalize cleanly on load.
            File.WriteAllText(tempFile, """{"LanguageCode":"zh-tw"}""");
            Assert.Equal("zh-hant", StudioUserPreferences.Load(tempFile).LanguageCode);

            File.WriteAllText(tempFile, """{"LanguageCode":"in"}""");
            Assert.Equal("id", StudioUserPreferences.Load(tempFile).LanguageCode);

            File.WriteAllText(tempFile, """{"LanguageCode":"not-a-locale"}""");
            Assert.Equal("tr", StudioUserPreferences.Load(tempFile).LanguageCode);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private static string[] ExtractPlaceholders(string value) =>
        PlaceholderRegex.Matches(value)
            .Select(m => m.Value)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();

    private static string LocateLocalesDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "MicBridge.UI", "Locales");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException($"Could not locate MicBridge.UI/Locales walking up from '{AppContext.BaseDirectory}'.");
    }
}
