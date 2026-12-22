namespace MicBridge.Core.DTOs;

/// <summary>
/// Metadata and local file output for an AI-generated voice clip produced via Google Gemini TTS.
/// </summary>
public sealed record AiAudioGenerationDto
{
    public string Title { get; init; } = string.Empty;
    public string Prompt { get; init; } = string.Empty;
    public string VoiceName { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public double DurationSeconds { get; init; }
    public double FileSizeKb { get; init; }
    public string ModelUsed { get; init; } = string.Empty;
}
