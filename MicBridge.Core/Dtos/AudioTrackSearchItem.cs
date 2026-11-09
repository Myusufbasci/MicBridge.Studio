namespace MicBridge.Core.Dtos;

/// <summary>
/// Semantik yapay zeka ses araması için Gemini modeline gönderilen özet kütüphane öğesi DTO nesnesi.
/// </summary>
public record AudioTrackSearchItem(int Id, string Title, string? CategoryName, IReadOnlyList<string> Tags);
