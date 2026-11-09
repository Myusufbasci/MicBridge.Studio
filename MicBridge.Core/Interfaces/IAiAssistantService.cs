namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;

/// <summary>
/// Google Gemini API ile entegre çalışan akıllı ses asistanı servis arayüzü.
/// </summary>
public interface IAiAssistantService
{
    Task<AiPresetSuggestion> GenerateVoicePresetAsync(string prompt);
    Task<AiTagSuggestion> SuggestTagsAsync(string audioTitle, IReadOnlyList<string> categoryNames);
    Task<AiSearchResult> SearchSoundSemanticAsync(string query, IReadOnlyList<AudioTrackSearchItem> library);
}
