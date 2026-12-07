using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;

namespace MicBridge.Business.AI;

/// <summary>
/// Deterministic offline demo helpers allowing the UI to offer an explicit
/// "Çevrimdışı Demo Önizleme" mode when evaluating without a live Google Gemini API key.
/// </summary>
public static class GeminiAiFallback
{
    public static AiPresetSuggestionDto GenerateOfflineDemoPreset(string prompt)
    {
        var normalized = (prompt ?? string.Empty).Trim();
        var lower = normalized.ToLowerInvariant();

        if (ContainsAny(lower, "radyo", "radio", "telsiz", "walkie", "retro", "eski", "telefon"))
        {
            return new AiPresetSuggestionDto
            {
                PresetName = "Retro Radyo Yayını",
                Description = "Orta frekansları öne çıkaran, alt ve üst bantları daraltan sıcak radyo/telsiz tonu (Çevrimdışı Demo).",
                PitchShiftSemitones = 0.0f,
                GateThresholdDb = -40.0f,
                EqLowGainDb = -9.5f,
                EqMidGainDb = 7.5f,
                EqHighGainDb = -7.0f,
                LimiterThresholdDb = -2.5f,
                RawPrompt = normalized
            };
        }

        if (ContainsAny(lower, "derin", "deep", "bass", "kalın", "sinema", "fragman", "trailer", "bariton"))
        {
            return new AiPresetSuggestionDto
            {
                PresetName = "Sinematik Derin Ses",
                Description = "Düşük frekans vurgusu ve hafif pes pitch kaydırmasıyla güçlü fragman sesi (Çevrimdışı Demo).",
                PitchShiftSemitones = -3.0f,
                GateThresholdDb = -46.0f,
                EqLowGainDb = 6.5f,
                EqMidGainDb = -1.5f,
                EqHighGainDb = 2.0f,
                LimiterThresholdDb = -1.5f,
                RawPrompt = normalized
            };
        }

        if (ContainsAny(lower, "robot", "siber", "cyber", "uzay", "sci-fi", "mekanik", "yapay"))
        {
            return new AiPresetSuggestionDto
            {
                PresetName = "Siber Robotik",
                Description = "Keskin orta-üst vurgu ve sıkı noise gate ile mekanik bilimkurgu tonu (Çevrimdışı Demo).",
                PitchShiftSemitones = -1.5f,
                GateThresholdDb = -36.0f,
                EqLowGainDb = -4.0f,
                EqMidGainDb = 5.5f,
                EqHighGainDb = 6.0f,
                LimiterThresholdDb = -3.0f,
                RawPrompt = normalized
            };
        }

        if (ContainsAny(lower, "ince", "sincap", "chipmunk", "helyum", "helium", "komik", "çocuk"))
        {
            return new AiPresetSuggestionDto
            {
                PresetName = "Helyum / İnce Ton",
                Description = "Yüksek pitch ve parlak tiz vurgusuyla eğlenceli yayın efekti (Çevrimdışı Demo).",
                PitchShiftSemitones = 5.5f,
                GateThresholdDb = -44.0f,
                EqLowGainDb = -5.0f,
                EqMidGainDb = 2.0f,
                EqHighGainDb = 4.5f,
                LimiterThresholdDb = -1.5f,
                RawPrompt = normalized
            };
        }

        if (ContainsAny(lower, "podcast", "yayın", "stream", "stüdyo", "studio", "net", "berrak", "temiz"))
        {
            return new AiPresetSuggestionDto
            {
                PresetName = "Stüdyo Podcast Netliği",
                Description = "Sıcak alt ton, dengeli orta frekans ve parlak vokal netliği sunan profesyonel yayın preseti (Çevrimdışı Demo).",
                PitchShiftSemitones = 0.0f,
                GateThresholdDb = -48.0f,
                EqLowGainDb = 3.0f,
                EqMidGainDb = 1.5f,
                EqHighGainDb = 3.5f,
                LimiterThresholdDb = -1.0f,
                RawPrompt = normalized
            };
        }

        return new AiPresetSuggestionDto
        {
            PresetName = "Dengeli Yayın Tonu",
            Description = $"'{(string.IsNullOrWhiteSpace(normalized) ? "Genel Yayın" : normalized)}' istemi için dengeli EQ ve limiter ayarları (Çevrimdışı Demo).",
            PitchShiftSemitones = 0.0f,
            GateThresholdDb = -45.0f,
            EqLowGainDb = 2.0f,
            EqMidGainDb = 1.0f,
            EqHighGainDb = 2.5f,
            LimiterThresholdDb = -1.2f,
            RawPrompt = normalized
        };
    }

    public static AiTagSuggestionDto SuggestOfflineTags(
        string fileNameOrTitle,
        IReadOnlyList<string>? availableCategories = null)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileNameOrTitle ?? string.Empty).Trim();
        var lower = baseName.ToLowerInvariant();
        var tags = new List<string>();
        var suggestedCategory = "Ses Efektleri";

        if (ContainsAny(lower, "alkış", "alkis", "applause", "cheer", "laugh", "gül", "kahkaha", "wow", "bruh", "meme"))
        {
            suggestedCategory = PickCategory(availableCategories, "Tepki", "Reaction", "Komedi", "Meme");
            tags.AddRange(new[] { "tepki", "yayın", "izleyici" });
        }
        else if (ContainsAny(lower, "intro", "outro", "jingle", "beat", "music", "müzik", "lofi", "synth", "bg"))
        {
            suggestedCategory = PickCategory(availableCategories, "Müzik", "Jingle", "Arka Plan");
            tags.AddRange(new[] { "müzik", "jingle", "arka-plan" });
        }
        else if (ContainsAny(lower, "alert", "ding", "bell", "notif", "bildirim", "horn", "airhorn", "siren", "uyarı"))
        {
            suggestedCategory = PickCategory(availableCategories, "Uyarı", "Bildirim", "Efekt");
            tags.AddRange(new[] { "bildirim", "uyarı", "efekt" });
        }
        else if (ContainsAny(lower, "game", "oyun", "kill", "win", "lose", "victory", "boss", "level", "coin", "xp"))
        {
            suggestedCategory = PickCategory(availableCategories, "Oyun", "Gaming", "Efekt");
            tags.AddRange(new[] { "oyun", "gaming", "aksiyon" });
        }
        else
        {
            suggestedCategory = PickCategory(availableCategories, "Efekt", "Genel");
            tags.AddRange(new[] { "ses", "soundboard", "stüdyo" });
        }

        // Add cleaned tokens from filename
        var tokens = baseName
            .Split(new[] { ' ', '_', '-', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length >= 3)
            .Take(3);

        tags.AddRange(tokens);

        var distinctTags = tags
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(6)
            .ToList();

        return new AiTagSuggestionDto
        {
            SuggestedCategory = suggestedCategory,
            Tags = distinctTags,
            Rationale = "Dosya adı ve anahtar kelimelere göre çevrimdışı kural tabanlı öneri üretildi."
        };
    }

    public static IReadOnlyList<AiSearchResultDto> SearchOfflineSemantic(
        string query,
        IReadOnlyList<AudioTrack> tracks)
    {
        if (string.IsNullOrWhiteSpace(query) || tracks is null || tracks.Count == 0)
        {
            return Array.Empty<AiSearchResultDto>();
        }

        var queryTokens = Tokenize(query);
        var expandedTokens = ExpandSynonyms(queryTokens);

        var results = new List<AiSearchResultDto>();

        foreach (var track in tracks)
        {
            var titleLower = track.Title.ToLowerInvariant();
            var tagsLower = track.Tags.ToLowerInvariant();
            var categoryLower = track.Category?.Name.ToLowerInvariant() ?? string.Empty;

            double score = 0;
            var matchedTerms = new List<string>();

            foreach (var token in expandedTokens)
            {
                if (titleLower.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 0.45;
                    matchedTerms.Add(token);
                }
                else if (tagsLower.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 0.30;
                    matchedTerms.Add(token);
                }
                else if (categoryLower.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    score += 0.25;
                    matchedTerms.Add(token);
                }
            }

            if (score <= 0)
            {
                continue;
            }

            var assignedSlot = track.SoundboardSlots?.FirstOrDefault()?.SlotNumber;
            results.Add(new AiSearchResultDto
            {
                AudioTrackId = track.Id,
                TrackTitle = track.Title,
                ConfidenceScore = Math.Round(Math.Clamp(score, 0.15, 0.99), 2),
                MatchReason = $"Çevrimdışı eşleşme: {string.Join(", ", matchedTerms.Distinct(StringComparer.OrdinalIgnoreCase).Take(4))}",
                AssignedSlotNumber = assignedSlot
            });
        }

        return results
            .OrderByDescending(r => r.ConfidenceScore)
            .ThenBy(r => r.TrackTitle, StringComparer.CurrentCultureIgnoreCase)
            .Take(8)
            .ToList();
    }

    private static bool ContainsAny(string text, params string[] keywords)
    {
        return keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private static string PickCategory(IReadOnlyList<string>? availableCategories, params string[] preferred)
    {
        if (availableCategories is not null && availableCategories.Count > 0)
        {
            foreach (var pref in preferred)
            {
                var match = availableCategories.FirstOrDefault(c =>
                    c.Contains(pref, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(match))
                {
                    return match;
                }
            }

            return availableCategories[0];
        }

        return preferred.FirstOrDefault() ?? "Genel";
    }

    private static List<string> Tokenize(string text)
    {
        return text
            .Split(new[] { ' ', ',', ';', '.', '!', '?', '-', '_' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length >= 2)
            .Distinct()
            .ToList();
    }

    private static List<string> ExpandSynonyms(List<string> tokens)
    {
        var set = new HashSet<string>(tokens, StringComparer.OrdinalIgnoreCase);

        var synonymGroups = new[]
        {
            new[] { "komik", "komedi", "gülme", "kahkaha", "meme", "funny", "laugh" },
            new[] { "alkış", "alkis", "tebrik", "zafer", "win", "victory", "applause", "cheer" },
            new[] { "uyarı", "bildirim", "alarm", "horn", "airhorn", "alert", "ding" },
            new[] { "müzik", "muzik", "intro", "outro", "jingle", "lofi", "beat", "music" },
            new[] { "oyun", "gaming", "game", "aksiyon", "boss", "level" },
            new[] { "hüzün", "üzgün", "fail", "kaybetme", "sad", "trombone" }
        };

        foreach (var group in synonymGroups)
        {
            if (group.Any(g => set.Contains(g)))
            {
                foreach (var word in group)
                {
                    set.Add(word);
                }
            }
        }

        return set.ToList();
    }
}
