using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MicBridge.Core.Dtos;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Ai;

/// <summary>
/// Google Gemini REST API (HttpClient + System.Text.Json) üzerinden preset üretimi, ses arama ve etiket önerisi sağlar.
/// </summary>
public class GeminiAiService : IAiAssistantService
{
    private const int MaxLibraryItems = 300;
    private const int MaxTags = 6;
    private const int MaxTagLength = 30;

    private const string SystemInstruction =
        "Sen MicBridge Studio adlı ses kartı ve soundboard uygulamasının asistanısın. " +
        "Yalnızca istenen JSON şemasına uygun yanıt ver. Açıklama ve gerekçeleri kısa ve Türkçe yaz.";

    private readonly HttpClient _http;
    private readonly GeminiOptions _options;

    public GeminiAiService(HttpClient httpClient, GeminiOptions options)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<AiPresetSuggestion> GenerateVoicePresetAsync(string prompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new EntityValidationException("Lütfen istediğiniz ses efektini yazın.", nameof(prompt));

        const string rules =
            "Kullanıcının tarif ettiği ses karakteri için mikrofon ses efekti parametreleri üret. İzin verilen aralıklar: " +
            "pitchShiftSemitones -12..12, gateThresholdDb -90..0, eqLowGainDb/eqMidGainDb/eqHighGainDb -18..18, " +
            "limiterThresholdDb -30..0. presetName 2-50 karakter olsun.";

        var schema = ObjectSchema(
            ("presetName", Str()), ("pitchShiftSemitones", Num()), ("gateThresholdDb", Num()),
            ("eqLowGainDb", Num()), ("eqMidGainDb", Num()), ("eqHighGainDb", Num()),
            ("limiterThresholdDb", Num()), ("description", Str()));

        var root = await GenerateJsonAsync($"{rules}\n\nİstek: {prompt.Trim()}", schema, cancellationToken);

        try
        {
            return new AiPresetSuggestion(
                RequireString(root, "presetName"),
                RequireNumber(root, "pitchShiftSemitones"),
                RequireNumber(root, "gateThresholdDb"),
                RequireNumber(root, "eqLowGainDb"),
                RequireNumber(root, "eqMidGainDb"),
                RequireNumber(root, "eqHighGainDb"),
                OptionalString(root, "description"),
                OptionalNumber(root, "limiterThresholdDb") ?? -0.1);
        }
        catch (KeyNotFoundException ex)
        {
            throw Malformed(ex);
        }
    }

    public async Task<AiSearchResult> SearchSoundSemanticAsync(string query, IReadOnlyList<AudioTrackSearchItem> library, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new EntityValidationException("Lütfen aramak istediğiniz sesi tarif edin.", nameof(query));
        ArgumentNullException.ThrowIfNull(library);

        var sent = library.Take(MaxLibraryItems).ToList();
        var items = new JsonArray();
        foreach (var t in sent)
        {
            items.Add(new JsonObject
            {
                ["id"] = t.Id,
                ["title"] = t.Title,
                ["category"] = t.CategoryName,
                ["tags"] = new JsonArray(t.Tags.Select(tag => (JsonNode?)JsonValue.Create(tag)).ToArray())
            });
        }

        var schema = ObjectSchema(("audioTrackId", Num(nullable: true)), ("reason", Str()));
        var text =
            "Aşağıdaki ses kütüphanesinden kullanıcının isteğine en uygun tek bir sesi seç. " +
            "audioTrackId kütüphanedeki bir id olmalı; uygun ses yoksa null döndür. reason kısa bir Türkçe gerekçe olsun.\n\n" +
            $"Kütüphane: {items.ToJsonString()}\n\nİstek: {query.Trim()}";

        var root = await GenerateJsonAsync(text, schema, cancellationToken);

        int? id = OptionalNumber(root, "audioTrackId") is { } n && n == Math.Floor(n) && Math.Abs(n) < int.MaxValue ? (int)n : null;
        var reason = OptionalString(root, "reason") ?? string.Empty;

        // The model may invent an id that is not in the library; it is rejected.
        if (id is not null && !sent.Any(t => t.Id == id))
        {
            id = null;
            reason = "Yapay zeka kütüphanede olmayan bir ses önerdi. Lütfen aramayı farklı kelimelerle deneyin.";
        }

        return new AiSearchResult(id, reason);
    }

    public async Task<AiTagSuggestion> SuggestTagsAsync(string audioTitle, IReadOnlyList<string> categoryNames, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(audioTitle))
            throw new EntityValidationException("Etiket önerisi için ses başlığı veya dosya adı gerekli.", nameof(audioTitle));
        ArgumentNullException.ThrowIfNull(categoryNames);

        var schema = ObjectSchema(("categoryName", Str(nullable: true)), ("tags", ArrayOfStrings()));
        var names = new JsonArray(categoryNames.Select(c => (JsonNode?)JsonValue.Create(c)).ToArray());
        var text =
            "Ses dosyasının adına bakarak bir kategori ve 3 ile 6 arasında etiket öner. " +
            $"categoryName yalnızca şu listeden biri olabilir, uygun yoksa null: {names.ToJsonString()}. " +
            "Etiketler küçük harfli, '#' işaretsiz ve kısa olsun.\n\n" +
            $"Dosya adı: {audioTitle.Trim()}";

        var root = await GenerateJsonAsync(text, schema, cancellationToken);

        var requested = OptionalString(root, "categoryName")?.Trim();
        // Only a name from the given list is returned, in its original spelling.
        var category = categoryNames.FirstOrDefault(c => string.Equals(c, requested, StringComparison.OrdinalIgnoreCase));

        var tags = new List<string>();
        if (root.TryGetProperty("tags", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var el in arr.EnumerateArray())
            {
                var tag = (el.ValueKind == JsonValueKind.String ? el.GetString() : null)?.Trim().TrimStart('#').ToLowerInvariant();
                if (!string.IsNullOrEmpty(tag) && tag.Length <= MaxTagLength && !tags.Contains(tag))
                    tags.Add(tag);
                if (tags.Count == MaxTags)
                    break;
            }
        }

        return new AiTagSuggestion(category, tags);
    }

    /// <summary>
    /// Gemini'ye tek bir generateContent isteği gönderir ve modelin ürettiği JSON nesnesini döndürür.
    /// </summary>
    private async Task<JsonElement> GenerateJsonAsync(string userText, JsonObject responseSchema, CancellationToken cancellationToken)
    {
        if (!_options.HasUsableKey)
            throw new AiServiceUnavailableException("Gemini API anahtarı tanımlı değil. Uygulama klasöründeki appsettings.json dosyasında Gemini bölümündeki ApiKey alanına yazın (örnek: appsettings.example.json) veya GEMINI_API_KEY ortam değişkenini ayarlayın.");

        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = SystemInstruction }) },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = userText })
            }),
            ["generationConfig"] = new JsonObject
            {
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = responseSchema
            }
        };

        var url = $"{_options.Endpoint.TrimEnd('/')}/{_options.Model}:generateContent";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        HttpRequestMessage? request = null;
        HttpResponseMessage? response = null;

        try
        {
            request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            // The key goes in a header, not the URL, so it never leaks into logs or error messages.
            request.Headers.Add("x-goog-api-key", _options.ApiKey);

            response = await _http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new AiServiceUnavailableException(StatusMessage(response.StatusCode));

            var json = await response.Content.ReadAsStringAsync(timeout.Token);
            using var doc = JsonDocument.Parse(json);
            var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(text))
                throw new FormatException("Boş yanıt.");

            using var payload = JsonDocument.Parse(text);
            if (payload.RootElement.ValueKind != JsonValueKind.Object)
                throw new FormatException("Yanıt bir JSON nesnesi değil.");
            return payload.RootElement.Clone();
        }
        catch (AiServiceUnavailableException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // the caller cancelled; this is not a service failure
        }
        catch (OperationCanceledException ex)
        {
            throw new AiServiceUnavailableException("Yapay zeka servisi zamanında yanıt vermedi. Lütfen tekrar deneyin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new AiServiceUnavailableException("Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            throw Malformed(ex);
        }
        finally
        {
            response?.Dispose();
            request?.Dispose();
        }
    }

    private static string StatusMessage(HttpStatusCode code) => (int)code switch
    {
        400 or 401 or 403 => "Gemini API anahtarı geçersiz veya yetkisiz. Anahtarınızı kontrol edin.",
        404 => "Gemini modeli bulunamadı. appsettings.json içindeki Gemini:Model değerini kontrol edin (örn. gemini-2.5-flash).",
        429 => "Gemini API kullanım kotası doldu. Biraz bekleyip tekrar deneyin.",
        >= 500 => "Gemini servisi şu anda yanıt veremiyor. Daha sonra tekrar deneyin.",
        _ => $"Gemini servisi beklenmeyen bir hata döndürdü ({(int)code})."
    };

    private static AiServiceUnavailableException Malformed(Exception inner) =>
        new("Yapay zekadan gelen yanıt anlaşılamadı. Lütfen tekrar deneyin.", inner);

    private static string RequireString(JsonElement o, string name) =>
        OptionalString(o, name) is { Length: > 0 } s ? s : throw new KeyNotFoundException(name);

    private static double RequireNumber(JsonElement o, string name) =>
        OptionalNumber(o, name) ?? throw new KeyNotFoundException(name);

    private static string? OptionalString(JsonElement o, string name) =>
        o.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static double? OptionalNumber(JsonElement o, string name) =>
        o.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetDouble() : null;

    private static JsonObject Str(bool nullable = false) => TypeSchema("STRING", nullable);
    private static JsonObject Num(bool nullable = false) => TypeSchema("NUMBER", nullable);

    private static JsonObject ArrayOfStrings() => new() { ["type"] = "ARRAY", ["items"] = Str() };

    private static JsonObject TypeSchema(string type, bool nullable)
    {
        var s = new JsonObject { ["type"] = type };
        if (nullable)
            s["nullable"] = true;
        return s;
    }

    private static JsonObject ObjectSchema(params (string Name, JsonObject Schema)[] props)
    {
        var properties = new JsonObject();
        foreach (var (name, schema) in props)
            properties[name] = schema;
        return new JsonObject { ["type"] = "OBJECT", ["properties"] = properties };
    }
}
