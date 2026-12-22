using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;

namespace MicBridge.Core.Interfaces;

/// <summary>
/// Contract for Google Gemini AI assistant features: natural-language preset generation,
/// smart audio track tagging, and semantic soundboard search.
/// </summary>
public interface IAiAssistantService
{
    bool IsApiKeyConfigured { get; }

    Task<AiPresetSuggestionDto> GenerateVoicePresetAsync(
        string userPrompt,
        CancellationToken cancellationToken = default);

    Task<AiTagSuggestionDto> SuggestTagsAsync(
        string fileNameOrTitle,
        IReadOnlyList<string>? availableCategories = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AiSearchResultDto>> SearchSoundSemanticAsync(
        string query,
        IReadOnlyList<AudioTrack> catalog,
        CancellationToken cancellationToken = default);

    Task<AiAudioGenerationDto> GenerateVoiceClipAsync(
        string textPrompt,
        string voiceName,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
