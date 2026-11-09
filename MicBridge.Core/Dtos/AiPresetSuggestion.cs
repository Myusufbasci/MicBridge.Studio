namespace MicBridge.Core.Dtos;

using MicBridge.Core.Entities;

/// <summary>
/// Gemini yapay zeka servisinden dönen ses efekti önerisi DTO nesnesi.
/// </summary>
public record AiPresetSuggestion(
    string PresetName,
    double PitchShiftSemitones,
    double GateThresholdDb,
    double EqLowGainDb,
    double EqMidGainDb,
    double EqHighGainDb,
    string? Description = null,
    double LimiterThresholdDb = -0.1)
{
    /// <summary>
    /// AI önerisini geçerli aralıklara kırparak (clamping) IsAiGenerated = true işaretli bir VoicePreset varlığına dönüştürür.
    /// </summary>
    public VoicePreset ToVoicePreset()
    {
        string name = string.IsNullOrWhiteSpace(PresetName) ? "AI Preset" : PresetName.Trim();
        if (name.Length < 2)
            name = name.PadRight(2, '_');
        if (name.Length > 50)
            name = name[..50];

        return new VoicePreset
        {
            PresetName = name,
            PitchShiftSemitones = Math.Clamp(PitchShiftSemitones, -12.0, 12.0),
            GateThresholdDb = Math.Clamp(GateThresholdDb, -90.0, 0.0),
            EqLowGainDb = Math.Clamp(EqLowGainDb, -18.0, 18.0),
            EqMidGainDb = Math.Clamp(EqMidGainDb, -18.0, 18.0),
            EqHighGainDb = Math.Clamp(EqHighGainDb, -18.0, 18.0),
            LimiterThresholdDb = Math.Clamp(LimiterThresholdDb, -30.0, 0.0),
            IsAiGenerated = true,
            Description = Description
        };
    }
}
