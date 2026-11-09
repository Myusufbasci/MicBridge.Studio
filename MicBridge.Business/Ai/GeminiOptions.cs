using System.Text.Json;

namespace MicBridge.Business.Ai;

/// <summary>
/// Gemini API bağlantı ayarları. Anahtar appsettings.json (git dışı) veya GEMINI_API_KEY ortam değişkeninden gelir.
/// </summary>
public class GeminiOptions
{
    public const string ApiKeyEnvironmentVariable = "GEMINI_API_KEY";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-2.5-flash";
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models/";
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Anahtarın gerçekten tanımlı olup olmadığını söyler; boş veya örnek dosyadaki yer tutucu değerler geçersizdir.
    /// </summary>
    public bool HasUsableKey =>
        !string.IsNullOrWhiteSpace(ApiKey)
        && !ApiKey.Contains("YOUR_", StringComparison.OrdinalIgnoreCase)
        && !ApiKey.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
        && !ApiKey.Contains("BURAYA", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// appsettings.json içindeki "Gemini" bölümünü okur; dosya yoksa veya bozuksa varsayılanlar kullanılır.
    /// GEMINI_API_KEY ortam değişkeni doluysa dosyadaki anahtarı ezer.
    /// </summary>
    public static GeminiOptions Load(string appSettingsPath)
    {
        var options = new GeminiOptions();

        try
        {
            if (File.Exists(appSettingsPath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(appSettingsPath));
                if (doc.RootElement.TryGetProperty("Gemini", out var section) && section.ValueKind == JsonValueKind.Object)
                {
                    options.ApiKey = ReadString(section, "ApiKey") ?? options.ApiKey;
                    options.Model = ReadString(section, "Model") ?? options.Model;
                    options.Endpoint = ReadString(section, "Endpoint") ?? options.Endpoint;
                    if (section.TryGetProperty("TimeoutSeconds", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var seconds) && seconds > 0)
                        options.TimeoutSeconds = seconds;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Broken or unreadable file: the key stays empty and the service reports a clear error at call time.
        }

        var envKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envKey))
            options.ApiKey = envKey.Trim();

        return options;
    }

    private static string? ReadString(JsonElement section, string name) =>
        section.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.GetString())
            ? p.GetString()
            : null;
}
