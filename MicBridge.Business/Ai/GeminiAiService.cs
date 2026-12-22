using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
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
using NAudio.Wave;

namespace MicBridge.Business.AI;

/// <summary>
/// Google Gemini REST API client providing natural-language voice DSP preset generation,
/// smart audio track tagging, and semantic soundboard search with strict JSON parsing
/// and user-friendly <see cref="AiServiceUnavailableException"/> handling.
/// </summary>
public sealed class GeminiAiService : IAiAssistantService
{
    private const string DefaultModel = "gemini-4-helium";
    private const string DefaultThinkingLevel = "LOW";
    private const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";
    private static readonly string[] FallbackModels = { "gemini-4-hydrogen" };
    private static readonly string[] TtsModels =
    {
        "gemini-3.8-flash-tts",
        "gemini-3.8-flash-lite-tts"
    };

    private static readonly Regex SampleRateRegex = new(
        @"rate=(\d+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
            ? $"Yapay zeka tarafından oluşturuldu: {Truncate(userPrompt.Trim(), 200)}"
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

    public async Task<AiAudioGenerationDto> GenerateVoiceClipAsync(
        string textPrompt,
        string voiceName,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(textPrompt))
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(textPrompt),
                "Ses üretmek için konuşma metni veya yönlendirme girmelisiniz.");
        }

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new AiServiceUnavailableException(
                "Yapay zeka API anahtarı yapılandırılmamış.");
        }

        var normalizedPrompt = textPrompt.Trim();
        var normalizedVoice = string.IsNullOrWhiteSpace(voiceName) ? "Puck" : voiceName.Trim();
        var targetDirectory = string.IsNullOrWhiteSpace(outputDirectory)
            ? Path.GetTempPath()
            : outputDirectory.Trim();

        var baseUrl = _configuration["Gemini:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = DefaultBaseUrl;
        }

        int? lastStatusCode = null;
        Exception? lastNetworkException = null;

        foreach (var ttsModel in TtsModels)
        {
            var endpoint = $"{baseUrl.TrimEnd('/')}/{ttsModel}:generateContent?key={Uri.EscapeDataString(apiKey)}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = normalizedPrompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseModalities = new[] { "AUDIO" },
                    speechConfig = new
                    {
                        voiceConfig = new
                        {
                            prebuiltVoiceConfig = new
                            {
                                voiceName = normalizedVoice
                            }
                        }
                    }
                }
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
                lastNetworkException = ex;
                continue;
            }

            using (response)
            {
                var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    var (rawAudioBytes, mimeType) = ExtractInlineAudioFromGeminiEnvelope(rawBody);
                    var wavBytes = EnsureWavBytes(rawAudioBytes, mimeType);

                    Directory.CreateDirectory(targetDirectory);
                    var baseFileName = $"ai_voice_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
                    var filePath = Path.Combine(targetDirectory, $"{baseFileName}.wav");
                    if (File.Exists(filePath))
                    {
                        filePath = Path.Combine(targetDirectory, $"{baseFileName}_{Guid.NewGuid().ToString("N")[..4]}.wav");
                    }

                    await File.WriteAllBytesAsync(filePath, wavBytes, cancellationToken).ConfigureAwait(false);

                    var sampleRate = ParseSampleRate(mimeType);
                    var durationSeconds = ComputeWavDurationSeconds(filePath, wavBytes.Length, sampleRate);
                    var fileSizeKb = Math.Round(wavBytes.Length / 1024.0, 1);

                    return new AiAudioGenerationDto
                    {
                        Title = BuildShortTitle(normalizedPrompt),
                        Prompt = normalizedPrompt,
                        VoiceName = normalizedVoice,
                        FilePath = filePath,
                        DurationSeconds = durationSeconds,
                        FileSizeKb = fileSizeKb,
                        ModelUsed = ttsModel
                    };
                }

                var statusCode = (int)response.StatusCode;
                lastStatusCode = statusCode;
                if (IsRetryableModelFailure(statusCode))
                {
                    continue;
                }

                throw new AiServiceUnavailableException(
                    $"TTS API hatası (HTTP {statusCode}). API anahtarınızı ve kota durumunuzu kontrol edin.",
                    statusCode);
            }
        }

        if (lastStatusCode.HasValue)
        {
            throw new AiServiceUnavailableException(
                $"TTS API hatası (HTTP {lastStatusCode.Value}). API anahtarınızı ve kota durumunuzu kontrol edin.",
                lastStatusCode.Value);
        }

        throw new AiServiceUnavailableException(
            "TTS sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin.",
            lastNetworkException!);
    }

    private async Task<string> SendGeminiPromptAsync(string prompt, CancellationToken cancellationToken)
    {
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new AiServiceUnavailableException(
                "Yapay zeka API anahtarı yapılandırılmamış.");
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

        var candidateModels = BuildCandidateModels(model.Trim());
        int? lastStatusCode = null;
        Exception? lastNetworkException = null;

        foreach (var candidateModel in candidateModels)
        {
            var endpoint = $"{baseUrl.TrimEnd('/')}/{candidateModel}:generateContent?key={Uri.EscapeDataString(apiKey)}";

            var generationConfig = new Dictionary<string, object>
            {
                ["responseMimeType"] = "application/json",
                ["temperature"] = 0.35
            };

            if (SupportsThinkingLevel(candidateModel) &&
                !string.Equals(thinkingLevel, "NONE", StringComparison.OrdinalIgnoreCase) &&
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
                lastNetworkException = ex;
                continue;
            }

            using (response)
            {
                var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return ExtractModelTextFromGeminiEnvelope(rawBody);
                }

                var statusCode = (int)response.StatusCode;
                lastStatusCode = statusCode;
                if (IsRetryableModelFailure(statusCode))
                {
                    continue;
                }

                throw new AiServiceUnavailableException(
                    $"API hatası (HTTP {statusCode}). API anahtarınızı ve kota durumunuzu kontrol edin.",
                    statusCode);
            }
        }

        if (lastStatusCode.HasValue)
        {
            throw new AiServiceUnavailableException(
                $"API hatası (HTTP {lastStatusCode.Value}). API anahtarınızı ve kota durumunuzu kontrol edin.",
                lastStatusCode.Value);
        }

        throw new AiServiceUnavailableException(
            "API sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin veya Çevrimdışı Demo Önizleme modunu kullanın.",
            lastNetworkException!);
    }

    private static List<string> BuildCandidateModels(string primaryModel)
    {
        var models = new List<string> { primaryModel };
        foreach (var fallback in FallbackModels)
        {
            if (!models.Contains(fallback, StringComparer.OrdinalIgnoreCase))
            {
                models.Add(fallback);
            }
        }

        return models;
    }

    private static bool SupportsThinkingLevel(string model)
    {
        return !model.StartsWith("gemini-2.5", StringComparison.OrdinalIgnoreCase) &&
               !model.StartsWith("gemini-2.0", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRetryableModelFailure(int statusCode)
    {
        return statusCode is 404 or 429 or 500 or 502 or 503 or 504;
    }

    private static string ExtractModelTextFromGeminiEnvelope(string rawResponseBody)
    {
        if (string.IsNullOrWhiteSpace(rawResponseBody))
        {
            throw new AiServiceUnavailableException("API boş yanıt döndürdü.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawResponseBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("API yanıtında aday sonuç (candidates) bulunamadı.");
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("API yanıt içeriği eksik.");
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
                throw new AiServiceUnavailableException("API metin içeriği boş döndü.");
            }

            return UnwrapJsonText(text);
        }
        catch (AiServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiServiceUnavailableException("API yanıtı geçerli JSON formatında değil.", ex);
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

    private static (byte[] AudioBytes, string MimeType) ExtractInlineAudioFromGeminiEnvelope(string rawResponseBody)
    {
        if (string.IsNullOrWhiteSpace(rawResponseBody))
        {
            throw new AiServiceUnavailableException("TTS API boş yanıt döndürdü.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawResponseBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("TTS yanıtında ses adayı bulunamadı.");
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() == 0)
            {
                throw new AiServiceUnavailableException("TTS yanıt içeriği eksik.");
            }

            foreach (var part in parts.EnumerateArray())
            {
                if (!part.TryGetProperty("inlineData", out var inlineData) ||
                    inlineData.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!inlineData.TryGetProperty("data", out var dataProp))
                {
                    continue;
                }

                var base64Data = dataProp.GetString();
                if (string.IsNullOrWhiteSpace(base64Data))
                {
                    continue;
                }

                var mimeType = inlineData.TryGetProperty("mimeType", out var mimeProp)
                    ? mimeProp.GetString() ?? "audio/wav"
                    : "audio/wav";

                var audioBytes = Convert.FromBase64String(base64Data);
                if (audioBytes.Length == 0)
                {
                    continue;
                }

                return (audioBytes, mimeType);
            }

            throw new AiServiceUnavailableException("TTS yanıtında ses verisi (inlineData) bulunamadı.");
        }
        catch (AiServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new AiServiceUnavailableException("TTS ses verisi çözümlenemedi.", ex);
        }
    }

    private static byte[] EnsureWavBytes(byte[] rawAudioBytes, string mimeType)
    {
        if (rawAudioBytes.Length >= 4 &&
            rawAudioBytes[0] == (byte)'R' &&
            rawAudioBytes[1] == (byte)'I' &&
            rawAudioBytes[2] == (byte)'F' &&
            rawAudioBytes[3] == (byte)'F')
        {
            return rawAudioBytes;
        }

        var sampleRate = ParseSampleRate(mimeType);
        return WrapPcmAsWav(rawAudioBytes, sampleRate, channels: 1, bitsPerSample: 16);
    }

    private static int ParseSampleRate(string? mimeType)
    {
        if (!string.IsNullOrWhiteSpace(mimeType))
        {
            var match = SampleRateRegex.Match(mimeType);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var rate) && rate is >= 8000 and <= 192000)
            {
                return rate;
            }
        }

        return 24000;
    }

    private static byte[] WrapPcmAsWav(byte[] pcmBytes, int sampleRate, short channels, short bitsPerSample)
    {
        var dataLength = pcmBytes.Length;
        var wav = new byte[44 + dataLength];
        var span = wav.AsSpan();

        var blockAlign = (short)(channels * (bitsPerSample / 8));
        var byteRate = sampleRate * blockAlign;

        // "RIFF"
        wav[0] = (byte)'R';
        wav[1] = (byte)'I';
        wav[2] = (byte)'F';
        wav[3] = (byte)'F';
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(4, 4), 36 + dataLength);

        // "WAVE"
        wav[8] = (byte)'W';
        wav[9] = (byte)'A';
        wav[10] = (byte)'V';
        wav[11] = (byte)'E';

        // "fmt "
        wav[12] = (byte)'f';
        wav[13] = (byte)'m';
        wav[14] = (byte)'t';
        wav[15] = (byte)' ';
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(16, 4), 16); // PCM chunk size
        BinaryPrimitives.WriteInt16LittleEndian(span.Slice(20, 2), 1);  // AudioFormat = 1 (PCM)
        BinaryPrimitives.WriteInt16LittleEndian(span.Slice(22, 2), channels);
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(24, 4), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(28, 4), byteRate);
        BinaryPrimitives.WriteInt16LittleEndian(span.Slice(32, 2), blockAlign);
        BinaryPrimitives.WriteInt16LittleEndian(span.Slice(34, 2), bitsPerSample);

        // "data"
        wav[36] = (byte)'d';
        wav[37] = (byte)'a';
        wav[38] = (byte)'t';
        wav[39] = (byte)'a';
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(40, 4), dataLength);

        Buffer.BlockCopy(pcmBytes, 0, wav, 44, dataLength);
        return wav;
    }

    private static double ComputeWavDurationSeconds(string filePath, int totalBytes, int fallbackSampleRate)
    {
        try
        {
            using var reader = new WaveFileReader(filePath);
            return Math.Round(reader.TotalTime.TotalSeconds, 2);
        }
        catch
        {
            var pcmBytes = Math.Max(0, totalBytes - 44);
            var bytesPerSecond = Math.Max(1, fallbackSampleRate * 2);
            return Math.Round((double)pcmBytes / bytesPerSecond, 2);
        }
    }

    private static string BuildShortTitle(string prompt)
    {
        var singleLine = Regex.Replace(prompt.Trim(), @"\s+", " ");
        if (string.IsNullOrWhiteSpace(singleLine))
        {
            return "AI Ses Klibi";
        }

        if (singleLine.Length <= 50)
        {
            return singleLine;
        }

        var cut = singleLine[..49].TrimEnd();
        return cut + "…";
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
