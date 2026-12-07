using MicBridge.Core.Entities;

namespace MicBridge.Core.DTOs;

/// <summary>
/// Structured voice DSP preset returned by Google Gemini AI from a natural-language prompt.
/// </summary>
public sealed record AiPresetSuggestionDto
{
    public string PresetName { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public float PitchShiftSemitones { get; init; }
    public float GateThresholdDb { get; init; } = -45.0f;
    public float EqLowGainDb { get; init; }
    public float EqMidGainDb { get; init; }
    public float EqHighGainDb { get; init; }
    public float LimiterThresholdDb { get; init; } = -1.0f;
    public string RawPrompt { get; init; } = string.Empty;

    /// <summary>
    /// Converts this AI suggestion into a validated domain <see cref="VoicePreset"/> entity.
    /// </summary>
    public VoicePreset ToEntity()
    {
        return new VoicePreset
        {
            PresetName = PresetName,
            Description = Description,
            PitchShiftSemitones = System.Math.Clamp(PitchShiftSemitones, -12f, 12f),
            GateThresholdDb = System.Math.Clamp(GateThresholdDb, -90f, 0f),
            EqLowGainDb = System.Math.Clamp(EqLowGainDb, -18f, 18f),
            EqMidGainDb = System.Math.Clamp(EqMidGainDb, -18f, 18f),
            EqHighGainDb = System.Math.Clamp(EqHighGainDb, -18f, 18f),
            LimiterThresholdDb = System.Math.Clamp(LimiterThresholdDb, -24f, 0f),
            IsAiGenerated = true
        };
    }
}
