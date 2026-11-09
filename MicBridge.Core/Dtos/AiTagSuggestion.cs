namespace MicBridge.Core.Dtos;

/// <summary>
/// Gemini yapay zeka servisi tarafından önerilen kategori ve etiket listesi DTO nesnesi.
/// </summary>
public record AiTagSuggestion(string? CategoryName, IReadOnlyList<string> Tags);
