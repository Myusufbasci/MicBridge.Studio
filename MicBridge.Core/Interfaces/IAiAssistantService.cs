namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;

/// <summary>
/// Google Gemini API ile entegre çalışan akıllı ses asistanı servis arayüzü.
/// </summary>
public interface IAiAssistantService
{
    // Cancelling the token aborts the HTTP call and throws OperationCanceledException (not an AI error).
    Task<AiPresetSuggestion> GenerateVoicePresetAsync(string prompt, CancellationToken cancellationToken = default);
    Task<AiTagSuggestion> SuggestTagsAsync(string audioTitle, IReadOnlyList<string> categoryNames, CancellationToken cancellationToken = default);
    Task<AiSearchResult> SearchSoundSemanticAsync(string query, IReadOnlyList<AudioTrackSearchItem> library, CancellationToken cancellationToken = default);
}
