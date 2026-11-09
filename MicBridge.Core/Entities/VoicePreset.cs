namespace MicBridge.Core.Entities;

using MicBridge.Core.Exceptions;

/// <summary>
/// Mikrofon canlı ses işleme parametrelerini (Pitch, Gate, EQ, Limiter) saklayan ses efekti profili.
/// </summary>
public class VoicePreset : BaseEntity
{
    private string _presetName = "Varsayılan";
    private double _pitchShiftSemitones;
    private double _gateThresholdDb = -60.0;
    private double _eqLowGainDb;
    private double _eqMidGainDb;
    private double _eqHighGainDb;
    private double _limiterThresholdDb = -0.1;

    /// <summary>
    /// Preset adı (2 ile 50 karakter arasında olmalıdır).
    /// </summary>
    public string PresetName
    {
        get => _presetName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new EntityValidationException("Preset adı boş olamaz.", nameof(PresetName));

            var trimmed = value.Trim();
            if (trimmed.Length < 2 || trimmed.Length > 50)
                throw new EntityValidationException("Preset adı 2 ile 50 karakter arasında olmalıdır.", nameof(PresetName));

            _presetName = trimmed;
        }
    }

    /// <summary>
    /// Perde kaydırma miktarı (-12 ile +12 yarım ton arasında).
    /// </summary>
    public double PitchShiftSemitones
    {
        get => _pitchShiftSemitones;
        set
        {
            if (value < -12.0 || value > 12.0)
                throw new EntityValidationException("Pitch shift değeri -12 ile +12 yarım ton arasında olmalıdır.", nameof(PitchShiftSemitones));

            _pitchShiftSemitones = value;
        }
    }

    /// <summary>
    /// Gürültü kapısı eşik değeri (-90 dB ile 0 dB arasında).
    /// </summary>
    public double GateThresholdDb
    {
        get => _gateThresholdDb;
        set
        {
            if (value < -90.0 || value > 0.0)
                throw new EntityValidationException("Noise gate eşik değeri -90 dB ile 0 dB arasında olmalıdır.", nameof(GateThresholdDb));

            _gateThresholdDb = value;
        }
    }

    /// <summary>
    /// Düşük frekans EQ kazancı (-18 dB ile +18 dB arasında).
    /// </summary>
    public double EqLowGainDb
    {
        get => _eqLowGainDb;
        set
        {
            if (value < -18.0 || value > 18.0)
                throw new EntityValidationException("Düşük frekans (Low) EQ kazancı -18 dB ile +18 dB arasında olmalıdır.", nameof(EqLowGainDb));

            _eqLowGainDb = value;
        }
    }

    /// <summary>
    /// Orta frekans EQ kazancı (-18 dB ile +18 dB arasında).
    /// </summary>
    public double EqMidGainDb
    {
        get => _eqMidGainDb;
        set
        {
            if (value < -18.0 || value > 18.0)
                throw new EntityValidationException("Orta frekans (Mid) EQ kazancı -18 dB ile +18 dB arasında olmalıdır.", nameof(EqMidGainDb));

            _eqMidGainDb = value;
        }
    }

    /// <summary>
    /// Yüksek frekans EQ kazancı (-18 dB ile +18 dB arasında).
    /// </summary>
    public double EqHighGainDb
    {
        get => _eqHighGainDb;
        set
        {
            if (value < -18.0 || value > 18.0)
                throw new EntityValidationException("Yüksek frekans (High) EQ kazancı -18 dB ile +18 dB arasında olmalıdır.", nameof(EqHighGainDb));

            _eqHighGainDb = value;
        }
    }

    /// <summary>
    /// Limiter tavan eşiği (-30 dB ile 0 dB arasında).
    /// </summary>
    public double LimiterThresholdDb
    {
        get => _limiterThresholdDb;
        set
        {
            if (value < -30.0 || value > 0.0)
                throw new EntityValidationException("Limiter eşik değeri -30 dB ile 0 dB arasında olmalıdır.", nameof(LimiterThresholdDb));

            _limiterThresholdDb = value;
        }
    }

    /// <summary>
    /// Presetin yapay zeka tarafından üretilip üretilmediği.
    /// </summary>
    public bool IsAiGenerated { get; set; }

    /// <summary>
    /// Preset açıklaması veya AI istem açıklaması.
    /// </summary>
    public string? Description { get; set; }

    public VoicePreset()
    {
    }

    public VoicePreset(string presetName)
    {
        PresetName = presetName;
    }

    public override string GetSummary() =>
        $"Ses Efekti: {PresetName} (Pitch: {PitchShiftSemitones:+#.0;-#.0;0} st, AI: {(IsAiGenerated ? "Evet" : "Hayır")})";
}
