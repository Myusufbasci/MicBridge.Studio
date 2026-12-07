using System;
using MicBridge.Core.DTOs;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MicBridge.Business.Audio;

/// <summary>
/// Manages an active soundboard slot voice: decodes WAV/MP3, normalizes channels and sample rate
/// to 48kHz stereo float for <see cref="MixingSampleProvider"/>, applies per-slot volume,
/// tracks playback progress, and notifies on completion.
/// </summary>
public sealed class SlotVoiceHandle : IDisposable
{
    public const int TargetSampleRate = 48000;
    public const int TargetChannels = 2;

    private readonly AudioFileReader _fileReader;
    private readonly LoopingAudioStream _loopingStream;
    private readonly VolumeSampleProvider _volumeProvider;
    private readonly CompletionTrackingSampleProvider _outputProvider;

    private volatile bool _isPlaying = true;
    private volatile bool _isDisposed;

    public SlotVoiceHandle(
        int slotNumber,
        string filePath,
        float volume,
        bool loop,
        bool triggersDucking,
        Action<SlotVoiceHandle>? onCompleted = null)
    {
        SlotNumber = slotNumber;
        FilePath = filePath;
        TriggersDucking = triggersDucking;

        _fileReader = new AudioFileReader(filePath);
        _loopingStream = new LoopingAudioStream(_fileReader, loop);

        ISampleProvider pipeline = _loopingStream.ToSampleProvider();

        // Normalize channel count to stereo (2ch)
        if (pipeline.WaveFormat.Channels == 1)
        {
            pipeline = new MonoToStereoSampleProvider(pipeline);
        }
        else if (pipeline.WaveFormat.Channels > TargetChannels)
        {
            var mux = new MultiplexingSampleProvider(new[] { pipeline }, TargetChannels);
            mux.ConnectInputToOutput(0, 0);
            mux.ConnectInputToOutput(1, 1);
            pipeline = mux;
        }

        // Resample to 48kHz if needed so MixingSampleProvider never fails on format mismatch
        if (pipeline.WaveFormat.SampleRate != TargetSampleRate)
        {
            pipeline = new WdlResamplingSampleProvider(pipeline, TargetSampleRate);
        }

        _volumeProvider = new VolumeSampleProvider(pipeline)
        {
            Volume = Math.Clamp(volume, 0.0f, 1.0f)
        };

        _outputProvider = new CompletionTrackingSampleProvider(_volumeProvider, () =>
        {
            _isPlaying = false;
            onCompleted?.Invoke(this);
        });
    }

    public int SlotNumber { get; }

    public string FilePath { get; }

    public bool TriggersDucking { get; }

    public bool IsLooping
    {
        get => _loopingStream.EnableLooping;
        set => _loopingStream.EnableLooping = value;
    }

    public float Volume
    {
        get => _volumeProvider.Volume;
        set => _volumeProvider.Volume = Math.Clamp(value, 0.0f, 1.0f);
    }

    public bool IsPlaying => _isPlaying && !_isDisposed;

    public double PositionSeconds => _isDisposed ? 0.0 : _loopingStream.PositionSeconds;

    public double DurationSeconds => _isDisposed ? 0.0 : _loopingStream.DurationSeconds;

    public ISampleProvider SampleProvider => _outputProvider;

    public SlotPlaybackStateDto CreateStateSnapshot()
    {
        return new SlotPlaybackStateDto
        {
            SlotNumber = SlotNumber,
            IsPlaying = IsPlaying,
            IsLooping = IsLooping,
            PositionSeconds = PositionSeconds,
            DurationSeconds = DurationSeconds
        };
    }

    public void Stop()
    {
        _isPlaying = false;
        _outputProvider.RequestStop();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _isPlaying = false;
        _outputProvider.RequestStop();

        try
        {
            _loopingStream.Dispose();
        }
        catch
        {
            // Ignore disposal errors from underlying audio stream.
        }
    }

    private sealed class CompletionTrackingSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _inner;
        private readonly Action _onCompleted;
        private volatile bool _stopRequested;
        private int _completedSignaled;

        public CompletionTrackingSampleProvider(ISampleProvider inner, Action onCompleted)
        {
            _inner = inner;
            _onCompleted = onCompleted;
        }

        public WaveFormat WaveFormat => _inner.WaveFormat;

        public void RequestStop()
        {
            _stopRequested = true;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            if (_stopRequested)
            {
                SignalCompletedOnce();
                return 0;
            }

            try
            {
                var read = _inner.Read(buffer, offset, count);
                if (read == 0)
                {
                    SignalCompletedOnce();
                }

                return read;
            }
            catch
            {
                SignalCompletedOnce();
                return 0;
            }
        }

        private void SignalCompletedOnce()
        {
            if (System.Threading.Interlocked.Exchange(ref _completedSignaled, 1) == 0)
            {
                _onCompleted();
            }
        }
    }
}
