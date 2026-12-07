using MicBridge.Core.Exceptions;

namespace MicBridge.Core.Entities;

/// <summary>
/// Voice DSP preset storing noise gate, 3-band EQ, pitch shift, and limiter settings.
/// Can be user-authored or generated via Google Gemini AI.
/// </summary>
public class VoicePreset : BaseEntity
{
    private string _presetName = string.Empty;
    private string _description = string.Empty;
    private float _pitchShiftSemitones;
    private float _gateThresholdDb = -45.0f;
    private float _eqLowGainDb;
    private float _eqMidGainDb;
    private float _eqHighGainDb;
    private float _limiterThresholdDb = -1.0f;

    public string PresetName
    {
        get => _presetName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(VoicePreset), nameof(PresetName), "Preset name cannot be empty.");
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 80)
            {
                throw new EntityValidationException(nameof(VoicePreset), nameof(PresetName), "Preset name cannot exceed 80 characters.");
            }

            _presetName = trimmed;
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length > 500)
            {
                throw new EntityValidationException(nameof(VoicePreset), nameof(Description), "Preset description cannot exceed 500 characters.");
            }

            _description = trimmed;
        }
    }

    public float PitchShiftSemitones
    {
        get => _pitchShiftSemitones;
        set => _pitchShiftSemitones = ValidateRange(value, -12.0f, 12.0f, nameof(PitchShiftSemitones));
    }

    public float GateThresholdDb
    {
        get => _gateThresholdDb;
        set => _gateThresholdDb = ValidateRange(value, -90.0f, 0.0f, nameof(GateThresholdDb));
    }

    public float EqLowGainDb
    {
        get => _eqLowGainDb;
        set => _eqLowGainDb = ValidateRange(value, -18.0f, 18.0f, nameof(EqLowGainDb));
    }

    public float EqMidGainDb
    {
        get => _eqMidGainDb;
        set => _eqMidGainDb = ValidateRange(value, -18.0f, 18.0f, nameof(EqMidGainDb));
    }

    public float EqHighGainDb
    {
        get => _eqHighGainDb;
        set => _eqHighGainDb = ValidateRange(value, -18.0f, 18.0f, nameof(EqHighGainDb));
    }

    public float LimiterThresholdDb
    {
        get => _limiterThresholdDb;
        set => _limiterThresholdDb = ValidateRange(value, -24.0f, 0.0f, nameof(LimiterThresholdDb));
    }

    public bool IsAiGenerated { get; set; }

    private static float ValidateRange(float value, float min, float max, string propertyName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value > max)
        {
            throw new EntityValidationException(
                nameof(VoicePreset),
                propertyName,
                $"{propertyName} must be between {min:0.#} and {max:0.#} (got {value:0.##}).");
        }

        return value;
    }

    public override string GetSummary()
    {
        var origin = IsAiGenerated ? "AI" : "Manual";
        return $"Preset #{Id}: {PresetName} ({origin}, Pitch={PitchShiftSemitones:+0.0;-0.0;0.0}st, EQ={EqLowGainDb:+0.#;-0.#;0}/{EqMidGainDb:+0.#;-0.#;0}/{EqHighGainDb:+0.#;-0.#;0} dB)";
    }
}
