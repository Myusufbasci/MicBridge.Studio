using System;
using NAudio.Wave;

namespace MicBridge.Business.Audio;

/// <summary>
/// Wraps a <see cref="WaveStream"/> to provide seamless optional looping and safe progress queries.
/// </summary>
public sealed class LoopingAudioStream : WaveStream
{
    private readonly WaveStream _sourceStream;
    private volatile bool _enableLooping;
    private volatile bool _hasEnded;

    public LoopingAudioStream(WaveStream sourceStream, bool enableLooping = false)
    {
        _sourceStream = sourceStream ?? throw new ArgumentNullException(nameof(sourceStream));
        _enableLooping = enableLooping;
    }

    public bool EnableLooping
    {
        get => _enableLooping;
        set => _enableLooping = value;
    }

    public bool HasEnded => _hasEnded;

    public double DurationSeconds => _sourceStream.TotalTime.TotalSeconds;

    public double PositionSeconds
    {
        get
        {
            try
            {
                return _sourceStream.CurrentTime.TotalSeconds;
            }
            catch
            {
                return 0.0;
            }
        }
    }

    public override WaveFormat WaveFormat => _sourceStream.WaveFormat;

    public override long Length => _sourceStream.Length;

    public override long Position
    {
        get => _sourceStream.Position;
        set => _sourceStream.Position = value;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var totalBytesRead = 0;

        while (totalBytesRead < count)
        {
            var bytesRead = _sourceStream.Read(buffer, offset + totalBytesRead, count - totalBytesRead);
            if (bytesRead == 0)
            {
                if (_sourceStream.Position == 0 || !_enableLooping)
                {
                    _hasEnded = true;
                    break;
                }

                _sourceStream.Position = 0;
            }
            else
            {
                totalBytesRead += bytesRead;
            }
        }

        return totalBytesRead;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _sourceStream.Dispose();
        }

        base.Dispose(disposing);
    }
}
