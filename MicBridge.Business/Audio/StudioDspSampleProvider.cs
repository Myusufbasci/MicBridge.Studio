using System;
using MicBridge.Core.Entities;
using NAudio.Dsp;
using NAudio.Wave;

namespace MicBridge.Business.Audio;

/// <summary>
/// Real-time microphone DSP chain:
/// 1. Bypassable block (controlled by <see cref="AreEffectsEnabled"/>): Noise Gate + 3-band BiQuad EQ (120Hz, 1kHz, 6kHz).
/// 2. Always-active block (never bypassed): Mic Gain + Smooth Ducking + Soft Master Limiter.
/// </summary>
public sealed class StudioDspSampleProvider : ISampleProvider
{
    private const float LowFreqHz = 120f;
    private const float MidFreqHz = 1000f;
    private const float HighFreqHz = 6000f;

    private readonly ISampleProvider _source;
    private readonly int _channels;
    private readonly int _sampleRate;
    private readonly Func<bool>? _duckingTriggerProvider;

    private readonly BiQuadFilter[] _lowFilters;
    private readonly BiQuadFilter[] _midFilters;
    private readonly BiQuadFilter[] _highFilters;

    private volatile bool _areEffectsEnabled = true;
    private volatile bool _isMicMuted;
    private volatile float _micGain = 1.0f;
    private volatile float _duckingAmount = 0.60f;
    private volatile bool _manualDuckingTrigger;
    private volatile float _gateThresholdDb = -45.0f;
    private volatile float _eqLowGainDb;
    private volatile float _eqMidGainDb;
    private volatile float _eqHighGainDb;
    private volatile float _limiterThresholdDb = -1.0f;
    private volatile bool _filtersDirty = true;

    private float _gateEnvelope;
    private float _gateGain = 1.0f;
    private float _duckingGain = 1.0f;

    private readonly float _gateAttackCoeff;
    private readonly float _gateReleaseCoeff;
    private readonly float _duckAttackCoeff;
    private readonly float _duckReleaseCoeff;

    public StudioDspSampleProvider(ISampleProvider source, Func<bool>? duckingTriggerProvider = null)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _duckingTriggerProvider = duckingTriggerProvider;
        _channels = Math.Max(1, source.WaveFormat.Channels);
        _sampleRate = Math.Max(8000, source.WaveFormat.SampleRate);

        _lowFilters = new BiQuadFilter[_channels];
        _midFilters = new BiQuadFilter[_channels];
        _highFilters = new BiQuadFilter[_channels];

        // Time-constant smoothing coefficients per frame
        _gateAttackCoeff = ComputeCoeff(_sampleRate, 0.005f);   // 5 ms
        _gateReleaseCoeff = ComputeCoeff(_sampleRate, 0.080f);  // 80 ms
        _duckAttackCoeff = ComputeCoeff(_sampleRate, 0.015f);   // 15 ms
        _duckReleaseCoeff = ComputeCoeff(_sampleRate, 0.180f);  // 180 ms

        RebuildFilters();
    }

    public WaveFormat WaveFormat => _source.WaveFormat;

    public bool AreEffectsEnabled
    {
        get => _areEffectsEnabled;
        set => _areEffectsEnabled = value;
    }

    public bool IsMicMuted
    {
        get => _isMicMuted;
        set => _isMicMuted = value;
    }

    public float MicGain
    {
        get => _micGain;
        set => _micGain = Math.Clamp(value, 0.0f, 2.5f);
    }

    /// <summary>
    /// Ducking attenuation depth in [0.0, 0.95]. E.g. 0.60 attenuates mic signal to 40% when ducking is triggered.
    /// </summary>
    public float DuckingAmount
    {
        get => _duckingAmount;
        set => _duckingAmount = Math.Clamp(value, 0.0f, 0.95f);
    }

    /// <summary>
    /// Allows tests or callers without a provider callback to trigger ducking directly.
    /// </summary>
    public bool IsDuckingTriggered
    {
        get => _manualDuckingTrigger || (_duckingTriggerProvider?.Invoke() ?? false);
        set => _manualDuckingTrigger = value;
    }

    /// <summary>
    /// True while smooth ducking attenuation is actively reducing the microphone signal.
    /// </summary>
    public bool IsDuckingActive => _duckingGain < 0.985f;

    public float CurrentDuckingGain => _duckingGain;

    public float GateThresholdDb
    {
        get => _gateThresholdDb;
        set => _gateThresholdDb = Math.Clamp(value, -90.0f, 0.0f);
    }

    public float EqLowGainDb
    {
        get => _eqLowGainDb;
        set
        {
            _eqLowGainDb = Math.Clamp(value, -18.0f, 18.0f);
            _filtersDirty = true;
        }
    }

    public float EqMidGainDb
    {
        get => _eqMidGainDb;
        set
        {
            _eqMidGainDb = Math.Clamp(value, -18.0f, 18.0f);
            _filtersDirty = true;
        }
    }

    public float EqHighGainDb
    {
        get => _eqHighGainDb;
        set
        {
            _eqHighGainDb = Math.Clamp(value, -18.0f, 18.0f);
            _filtersDirty = true;
        }
    }

    public float LimiterThresholdDb
    {
        get => _limiterThresholdDb;
        set => _limiterThresholdDb = Math.Clamp(value, -24.0f, 0.0f);
    }

    public void ApplyPreset(VoicePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        _gateThresholdDb = Math.Clamp(preset.GateThresholdDb, -90.0f, 0.0f);
        _eqLowGainDb = Math.Clamp(preset.EqLowGainDb, -18.0f, 18.0f);
        _eqMidGainDb = Math.Clamp(preset.EqMidGainDb, -18.0f, 18.0f);
        _eqHighGainDb = Math.Clamp(preset.EqHighGainDb, -18.0f, 18.0f);
        _limiterThresholdDb = Math.Clamp(preset.LimiterThresholdDb, -24.0f, 0.0f);
        _filtersDirty = true;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var samplesRead = _source.Read(buffer, offset, count);
        if (samplesRead <= 0)
        {
            return samplesRead;
        }

        if (_filtersDirty)
        {
            RebuildFilters();
            _filtersDirty = false;
        }

        var muted = _isMicMuted;
        if (muted)
        {
            Array.Clear(buffer, offset, samplesRead);
            return samplesRead;
        }

        var effectsEnabled = _areEffectsEnabled;
        var micGain = _micGain;
        var gateThresholdLinear = DbToLinear(_gateThresholdDb);
        var limiterCeiling = DbToLinear(_limiterThresholdDb);
        var duckTriggered = IsDuckingTriggered;
        var targetDuckGain = duckTriggered ? (1.0f - _duckingAmount) : 1.0f;

        var frameCount = samplesRead / _channels;
        for (var frame = 0; frame < frameCount; frame++)
        {
            var baseIndex = offset + (frame * _channels);

            // Compute frame peak for stereo-linked noise gate
            var frameAbsPeak = 0f;
            for (var ch = 0; ch < _channels; ch++)
            {
                var absVal = MathF.Abs(buffer[baseIndex + ch]);
                if (absVal > frameAbsPeak)
                {
                    frameAbsPeak = absVal;
                }
            }

            // Update smooth ducking envelope (always active, never bypassed)
            var duckCoeff = targetDuckGain < _duckingGain ? _duckAttackCoeff : _duckReleaseCoeff;
            _duckingGain += duckCoeff * (targetDuckGain - _duckingGain);

            // Update noise gate envelope when effects are enabled
            if (effectsEnabled)
            {
                var envCoeff = frameAbsPeak > _gateEnvelope ? _gateAttackCoeff : _gateReleaseCoeff;
                _gateEnvelope += envCoeff * (frameAbsPeak - _gateEnvelope);

                var targetGateGain = _gateEnvelope >= gateThresholdLinear ? 1.0f : 0.0f;
                var gateCoeff = targetGateGain > _gateGain ? _gateAttackCoeff : _gateReleaseCoeff;
                _gateGain += gateCoeff * (targetGateGain - _gateGain);
            }

            for (var ch = 0; ch < _channels; ch++)
            {
                var sample = buffer[baseIndex + ch];

                // Bypassable stage: Noise Gate + 3-band EQ
                if (effectsEnabled)
                {
                    sample *= _gateGain;
                    sample = _lowFilters[ch].Transform(sample);
                    sample = _midFilters[ch].Transform(sample);
                    sample = _highFilters[ch].Transform(sample);
                }

                // Non-bypassable stage: Gain + Ducking + Soft Limiter
                sample *= micGain;
                sample *= _duckingGain;
                sample = ApplySoftLimiter(sample, limiterCeiling);

                // Flush denormals
                if (MathF.Abs(sample) < 1e-20f)
                {
                    sample = 0f;
                }

                buffer[baseIndex + ch] = sample;
            }
        }

        return samplesRead;
    }

    private void RebuildFilters()
    {
        var low = _eqLowGainDb;
        var mid = _eqMidGainDb;
        var high = _eqHighGainDb;

        for (var ch = 0; ch < _channels; ch++)
        {
            _lowFilters[ch] = BiQuadFilter.PeakingEQ(_sampleRate, LowFreqHz, 0.8f, low);
            _midFilters[ch] = BiQuadFilter.PeakingEQ(_sampleRate, MidFreqHz, 1.0f, mid);
            _highFilters[ch] = BiQuadFilter.PeakingEQ(_sampleRate, HighFreqHz, 0.8f, high);
        }
    }

    private static float ApplySoftLimiter(float sample, float ceiling)
    {
        var safeCeiling = Math.Clamp(ceiling, 0.05f, 1.0f);
        var abs = MathF.Abs(sample);
        if (abs <= safeCeiling)
        {
            return sample;
        }

        // Smooth knee compression capped strictly at safeCeiling
        var excess = abs - safeCeiling;
        var compressed = safeCeiling * (1.0f - (0.05f * MathF.Exp(-excess / safeCeiling)));
        var limited = MathF.Min(safeCeiling, MathF.Max(safeCeiling * 0.95f, compressed));
        return sample >= 0f ? limited : -limited;
    }

    private static float DbToLinear(float db) => MathF.Pow(10.0f, db / 20.0f);

    private static float ComputeCoeff(int sampleRate, float timeSeconds)
    {
        if (timeSeconds <= 0f)
        {
            return 1.0f;
        }

        return 1.0f - MathF.Exp(-1.0f / (sampleRate * timeSeconds));
    }
}
