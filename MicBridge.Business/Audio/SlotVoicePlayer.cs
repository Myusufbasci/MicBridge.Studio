namespace MicBridge.Business.Audio;

using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using NAudio.Wave;

/// <summary>
/// Soundboard slotunun tek bir çalınışı (voice). Önbellekteki sesi slotun ses seviyesi ve döngü ayarıyla
/// miksere verir; durdurulunca tıklama olmasın diye 10 ms'de kısılarak biter.
/// </summary>
public sealed class SlotVoicePlayer : ISampleProvider, IAudioPlayer
{
    private const int FadeOutFrames = AudioFormats.SampleRate / 100;
    private const int Idle = 0;
    private const int Playing = 1;
    private const int Stopping = 2;
    private const int Finished = 3;

    private readonly float[] _data;
    private int _position;
    private int _fadeRemaining;
    private int _state = Idle;

    public SlotVoicePlayer(int slotNumber, CachedSound sound, float volume, bool loop, bool triggersDucking)
    {
        if (volume < 0f || volume > 1f)
            throw new InvalidAudioVolumeException(volume);

        SlotNumber = slotNumber;
        _data = sound.AudioData;
        Volume = volume;
        Loop = loop;
        TriggersDucking = triggersDucking;
    }

    public int SlotNumber { get; }
    public float Volume { get; }
    public bool Loop { get; }
    public bool TriggersDucking { get; }

    public string Name => SlotNumber == 0 ? "Kütüphane" : $"Favori {SlotNumber}";

    /// <summary>Çalma konumu (saniye); ses iş parçacığı ilerletir, arayüz okur.</summary>
    public double PositionSeconds => Volatile.Read(ref _position) / (double)(AudioFormats.SampleRate * AudioFormats.Channels);
    public WaveFormat WaveFormat => AudioFormats.Shared;

    /// <summary>Ses duyuluyor ve durdurma istenmedi.</summary>
    public bool IsPlaying => Volatile.Read(ref _state) == Playing;

    /// <summary>Ses bitti (veya kısılarak durdu); mikser onu çoktan çıkardı.</summary>
    public bool IsFinished => Volatile.Read(ref _state) == Finished;

    /// <summary>Baştan başlatır. Miksere eklenmeden önce çağrılmalıdır.</summary>
    public void Play()
    {
        _position = 0;
        _fadeRemaining = FadeOutFrames;
        Volatile.Write(ref _state, Playing);
    }

    public void Stop()
    {
        if (Interlocked.CompareExchange(ref _state, Stopping, Playing) != Playing)
            Interlocked.CompareExchange(ref _state, Finished, Idle);
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int state = Volatile.Read(ref _state);
        if (state != Playing && state != Stopping)
            return 0;

        bool stopping = state == Stopping;
        int written = 0;
        bool ended = false;
        while (written <= count - AudioFormats.Channels)
        {
            if (_position >= _data.Length)
            {
                if (!Loop)
                {
                    ended = true;
                    break;
                }

                _position = 0;
            }

            float gain = Volume;
            if (stopping)
            {
                if (_fadeRemaining == 0)
                {
                    ended = true;
                    break;
                }

                gain *= _fadeRemaining-- / (float)FadeOutFrames;
            }

            buffer[offset + written] = _data[_position] * gain;
            buffer[offset + written + 1] = _data[_position + 1] * gain;
            written += AudioFormats.Channels;
            _position += AudioFormats.Channels;
        }

        if (ended)
            Volatile.Write(ref _state, Finished);

        return written;
    }
}
