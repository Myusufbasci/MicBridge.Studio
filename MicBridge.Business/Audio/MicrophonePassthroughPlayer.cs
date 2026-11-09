namespace MicBridge.Business.Audio;

using MicBridge.Core.Interfaces;
using NAudio.CoreAudioApi;
using NAudio.Wave;

/// <summary>
/// Seçilen mikrofondan WASAPI ile yakalanan sesi ortak formata (48 kHz stereo float) çevirip ses yoluna veren
/// oynatıcı. Yakalama yoksa sessizlik üretir; her okumada istenen örnek sayısını döndürür.
/// </summary>
public sealed class MicrophonePassthroughPlayer : ISampleProvider, IAudioPlayer, IDisposable
{
    private const int CaptureBufferMs = 20;
    private static readonly TimeSpan MaxQueuedAudio = TimeSpan.FromMilliseconds(120);

    private readonly WasapiCapture _capture;
    private readonly BufferedWaveProvider _buffer;
    private readonly ISampleProvider _output;
    private volatile bool _isPlaying;

    public MicrophonePassthroughPlayer(MMDevice device)
    {
        Name = device.FriendlyName;
        _capture = new WasapiCapture(device, false, CaptureBufferMs);

        // WASAPI reports WAVE_FORMAT_EXTENSIBLE, which NAudio's sample converters do not accept directly.
        _buffer = new BufferedWaveProvider(_capture.WaveFormat.AsStandardWaveFormat())
        {
            BufferDuration = TimeSpan.FromMilliseconds(500),
            DiscardOnBufferOverflow = true,
            ReadFully = true,
        };
        _output = AudioFormats.ToShared(_buffer.ToSampleProvider());
        _capture.DataAvailable += OnDataAvailable;
        _capture.RecordingStopped += OnRecordingStopped;
    }

    /// <summary>Yakalama bir hatayla durduğunda Türkçe mesajla tetiklenir.</summary>
    public event EventHandler<string>? Error;

    public string Name { get; }
    public bool IsPlaying => _isPlaying;
    public WaveFormat WaveFormat => AudioFormats.Shared;

    public void Play()
    {
        if (_isPlaying)
            return;

        _buffer.ClearBuffer();
        _capture.StartRecording();
        _isPlaying = true;
    }

    public void Stop()
    {
        if (!_isPlaying)
            return;

        _isPlaying = false;
        _capture.StopRecording();
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int read = _output.Read(buffer, offset, count);
        if (read < count)
            Array.Clear(buffer, offset + read, count - read);

        return count;
    }

    public void Dispose()
    {
        Stop();
        _capture.DataAvailable -= OnDataAvailable;
        _capture.RecordingStopped -= OnRecordingStopped;
        _capture.Dispose();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        // Capture and render clocks drift apart; dropping the backlog keeps the voice from lagging further over time.
        // shortcut: this is an audible micro-gap every few minutes at worst; upgrade to adaptive resampling if it matters.
        if (_buffer.BufferedDuration > MaxQueuedAudio)
            _buffer.ClearBuffer();

        _buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        _isPlaying = false;
        if (e.Exception != null)
            Error?.Invoke(this, $"Mikrofon kaydı durdu ({Name}). Aygıt çıkarılmış veya başka bir uygulama tarafından kullanılıyor olabilir.");
    }
}
