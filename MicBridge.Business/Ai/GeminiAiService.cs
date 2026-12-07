using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace MicBridge.Business.AI;

/// <summary>
/// Google Gemini REST API client providing natural-language voice DSP preset generation,
/// smart audio track tagging, and semantic soundboard search with strict JSON parsing
/// and user-friendly <see cref="AiServiceUnavailableException"/> handling.
/// </summary>
public sealed class GeminiAiService : IAiAssistantService
{
    private const string DefaultModel = "gemini-4-hydrogen";
    private const string DefaultThinkingLevel = "LOW";
    private const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private static readonly Regex MarkdownFenceRegex = new(
        @"^```(?:json)?\s*([\s\S]*?)\s*```$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public GeminiAiService(IConfiguration configuration, HttpClient httpClient)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public bool IsApiKeyConfigured => !string.IsNullOrWhiteSpace(ResolveApiKey());

    public async Task<AiPresetSuggestionDto> GenerateVoicePresetAsync(
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userPrompt))
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                nameof(userPrompt),
                "Yapay zeka preset önerisi için bir açıklama girmelisiniz.");
        }

        var prompt = $$"""
            You are an expert audio DSP engineer for MicBridge Studio (a Windows broadcast mixer & soundboard).
            Convert the user's request into a single voice DSP preset in STRICT JSON matching this schema:
            {
              "presetName": "string (max 60 chars, Turkish or matching user's language)",
              "description": "string (concise 1-2 sentence explanation)",
              "pitchShiftSemitones": number (-12.0 to 12.0),
              "gateThresholdDb": number (-90.0 to 0.0),
              "eqLowGainDb": number (-18.0 to 18.0),
              "eqMidGainDb": number (-18.0 to 18.0),
              "eqHighGainDb": number (-18.0 to 18.0),
              "limiterThresholdDb": number (-24.0 to 0.0)
            }
            User request: {{userPrompt.Trim()}}
            """;

        var jsonText = await SendGeminiPromptAsync(prompt, cancellationToken).ConfigureAwait(false);
        var payload = DeserializePayload<PresetPayload>(jsonText, "Ses preseti JSON yanıtı çözümlenemedi.");

        var name = string.IsNullOrWhiteSpace(payload.PresetName)
            ? "AI Ses Preseti"
            : Truncate(payload.PresetName.Trim(), 80);

        var description = string.IsNullOrWhiteSpace(payload.Description)
            ? $"Gemini AI tarafından oluşturuldu: {Truncate(userPrompt.Trim(), 200)}"
            : Truncate(payload.Description.Trim(), 500);

        return new AiPresetSuggestionDto
        {
            PresetName = name,
            Description = description,
            PitchShiftSemitones = Math.Clamp(payload.PitchShiftSemitones, -12.0f, 12.0f),
            GateThresholdDb = Math.Clamp(payload.GateThresholdDb, -90.0f, 0.0f),
            EqLowGainDb = Math.Clamp(payload.EqLowGainDb, -18.0f, 18.0f),
            EqMidGainDb = Math.Clamp(payload.EqMidGainDb, -18.0f, 18.0f),
            EqHighGainDb = Math.Clamp(payload.EqHighGainDb, -18.0f, 18.0f),
            LimiterThresholdDb = Math.Clamp(payload.LimiterThresholdDb, -24.0f, 0.0f),
            RawPrompt = userPrompt.Trim()
        };
    }

    public async Task<AiTagSuggestionDto> SuggestTagsAsync(
        string fileNameOrTitle,
        IReadOnlyList<string>? availableCategories = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrTitle))
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(fileNameOrTitle),
                "Etiket önerisi için dosya adı veya ses başlığı gereklidir.");
        }

        var categoriesText = availableCategories is { Count: > 0 }
            ? string.Join(", ", availableCategories)
            : "Tepki, Müzik, Efekt, Oyun, Bildirim";

        var prompt = $$"""
            You are an audio library curator for MicBridge Studio.
            Analyze this sound title/filename and return STRICT JSON:
            {
              "suggestedCategory": "string (pick one from available categories if suitable)",
              "tags": ["tag1", "tag2", "tag3", "tag4"],
              "rationale": "string (short Turkish explanation)"
            }
            Available categories: {{categoriesText}}
            Sound title/filename: {{fileNameOrTitle.Trim()}}
            """;

        var jsonText = await SendGeminiPromptAsync(prompt, cancellationToken).ConfigureAwait(false);
        var payload = DeserializePayload<TagPayload>(jsonText, "Etiket önerisi JSON yanıtı çözümlenemedi.");

        var tags = (payload.Tags ?? new List<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToList();

        return new AiTagSuggestionDto
        {
            SuggestedCategory = string.IsNullOrWhiteSpace(payload.SuggestedCategory)
                ? (availableCategories?.FirstOrDefault() ?? "Efekt")
                : payload.SuggestedCategory.Trim(),
            Tags = tags,
            Rationale = payload.Rationale?.Trim() ?? string.Empty
        };
    }

    public async Task<IReadOnlyList<AiSearchResultDto>> SearchSoundSemanticAsync(
        string query,
        IReadOnlyList<AudioTrack> catalog,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query) || catalog is null || catalog.Count == 0)
        {
            return Array.Empty<AiSearchResultDto>();
        }

        var catalogSnapshot = catalog.Select(t => new
        {
            id = t.Id,
            title = t.Title,
            category = t.Category?.Name ?? string.Empty,
            tags = t.Tags
        });

        var catalogJson = JsonSerializer.Serialize(catalogSnapshot);

        var prompt = $$"""
            You are a semantic soundboard search engine for MicBridge Studio.
            Match the user's natural-language query against the provided catalog and return STRICT JSON:
            {
              "results": [
                {
                  "audioTrackId": 1,
                  "confidenceScore": 0.92,
                  "matchReason": "short Turkish explanation"
                }
              ]
            }
            Return at most 6 relevant matches ordered by confidenceScore descending.
            User query: {{query.Trim()}}
            Catalog JSON: {{catalogJson}}
            """;

        var jsonText = await SendGeminiPromptAsync(prompt, cancellationToken).ConfigureAwait(false);
        var payload = DeserializePayload<SearchResponsePayload>(jsonText, "Anlamsal arama JSON yanıtı çözümlenemedi.");

        var trackMap = catalog.ToDictionary(t => t.Id);
        var results = new List<AiSearchResultDto>();

        if (payload.Results is not null)
        {
            foreach (var item in payload.Results)
            {
                if (!trackMap.TryGetValue(item.AudioTrackId, out var track))
                {
                    continue;
                }

                results.Add(new AiSearchResultDto
                {
                    AudioTrackId = track.Id,
                    TrackTitle = track.Title,
                    ConfidenceScore = Math.Round(Math.Clamp(item.ConfidenceScore, 0.0, 1.0), 2),
                    MatchReason = string.IsNullOrWhiteSpace(item.MatchReason)
                        ? "Yapay zeka anlamsal eşleşmesi"
                        : item.MatchReason.Trim(),
                    AssignedSlotNumber = track.SoundboardSlots?.FirstOrDefault()?.SlotNumber
                });
            }
        }

        return results
            .OrderByDescending(r => r.ConfidenceScore)
            .ToList();
    }

    private async Task<string> SendGeminiPromptAsync(string prompt, CancellationToken cancellationToken)
    {
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new AiServiceUnavailableException(
                "Google Gemini API anahtarı yapılandırılmamış. Lütfen appsettings.local.json dosyasına 'Gemini:ApiKey' ekleyin veya GEMINI_API_KEY ortam değişkenini tanımlayın.");
        }

        var model = _configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(model))
        {
            model = DefaultModel;
        }

        var baseUrl = _configuration["Gemini:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = DefaultBaseUrl;
        }

        var thinkingLevel = _configuration["Gemini:ThinkingLevel"];
        if (string.IsNullOrWhiteSpace(thinkingLevel))
        {
            thinkingLevel = DefaultThinkingLevel;
        }
        else
        {
            thinkingLevel = thinkingLevel.Trim().ToUpperInvariant();
        }

        var endpoint = $"{baseUrl.TrimEnd('/')}/{model.Trim()}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        var generationConfig = new Dictionary<string, object>
        {
            ["responseMimeType"] = "application/json",
            ["temperature"] = 0.35
        };

        if (!string.Equals(thinkingLevel, "NONE", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(thinkingLevel, "OFF", StringComparison.OrdinalIgnoreCase))
        {
            generationConfig["thinkingConfig"] = new
            {
                thinkingLevel
            };
        }

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
        };

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiServiceUnavailableException(
                "Google Gemini API sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin veya Çevrimdışı Demo Önizleme modunu kullanın.",
                ex);
        }

        using (response)
        {
            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                throw new AiServiceUnavailableException(
                    $"Google Gemini API hatası (HTTP {statusCode}). API anahtarınızı ve kota durumunuzu kontrol edin.",
                    statusCode);
            }

            return ExtractModelTextFromGeminiEnvelope(rawBody);
        }
    }

    private static string ExtractModelTextFromGeminiEnvelope(string rawResponseBody)
    {
        if (string.IsNullOrWhiteSpace(rawResponseBody))
        {
            throw new AiServiceUnavailableException("Gemini API boş yanıt döndürdü.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawResponseBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("Gemini API yanıtında aday sonuç (candidates) bulunamadı.");
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("Gemini API yanıt içeriği eksik.");
            }

            string? text = null;
            string? fallbackText = null;
            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("text", out var textProp))
                {
                    continue;
                }

                var candidateText = textProp.GetString();
                if (string.IsNullOrWhiteSpace(candidateText))
                {
                    continue;
                }

                var isThought = part.TryGetProperty("thought", out var thoughtProp) &&
                    thoughtProp.ValueKind == JsonValueKind.True;
                if (!isThought)
                {
                    text = candidateText;
                    break;
                }

                fallbackText ??= candidateText;
            }

            text ??= fallbackText;

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new AiServiceUnavailableException("Gemini API metin içeriği boş döndü.");
            }

            return UnwrapJsonText(text);
        }
        catch (AiServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiServiceUnavailableException("Gemini API yanıtı geçerli JSON formatında değil.", ex);
        }
    }

    internal static string UnwrapJsonText(string text)
    {
        var trimmed = text.Trim();
        var fenceMatch = MarkdownFenceRegex.Match(trimmed);
        if (fenceMatch.Success)
        {
            return fenceMatch.Groups[1].Value.Trim();
        }

        // Fallback: extract first JSON object or array block if surrounded by prose
        var firstBrace = trimmed.IndexOf('{');
        var lastBrace = trimmed.LastIndexOf('}');
        if (firstBrace >= 0 && lastBrace > firstBrace)
        {
            return trimmed[firstBrace..(lastBrace + 1)];
        }

        return trimmed;
    }

    private static TPayload DeserializePayload<TPayload>(string jsonText, string errorMessage)
        where TPayload : class
    {
        try
        {
            var payload = JsonSerializer.Deserialize<TPayload>(jsonText, JsonOptions);
            if (payload is null)
            {
                throw new AiServiceUnavailableException(errorMessage);
            }

            return payload;
        }
        catch (AiServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiServiceUnavailableException(errorMessage, ex);
        }
    }

    private string? ResolveApiKey()
    {
        var configured = _configuration["Gemini:ApiKey"];
        if (IsValidKeyValue(configured))
        {
            return configured!.Trim();
        }

        var envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (IsValidKeyValue(envKey))
        {
            return envKey!.Trim();
        }

        return null;
    }

    private static bool IsValidKeyValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("REPLACE", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("API_KEY", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private sealed class PresetPayload
    {
        public string? PresetName { get; set; }
        public string? Description { get; set; }
        public float PitchShiftSemitones { get; set; }
        public float GateThresholdDb { get; set; } = -45.0f;
        public float EqLowGainDb { get; set; }
        public float EqMidGainDb { get; set; }
        public float EqHighGainDb { get; set; }
        public float LimiterThresholdDb { get; set; } = -1.0f;
    }

    private sealed class TagPayload
    {
        public string? SuggestedCategory { get; set; }
        public List<string>? Tags { get; set; }
        public string? Rationale { get; set; }
    }

    private sealed class SearchResponsePayload
    {
        public List<SearchItemPayload>? Results { get; set; }
    }

    private sealed class SearchItemPayload
    {
        public int AudioTrackId { get; set; }
        public double ConfidenceScore { get; set; }
        public string? MatchReason { get; set; }
    }
}
