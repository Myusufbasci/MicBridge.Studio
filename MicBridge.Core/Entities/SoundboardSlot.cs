namespace MicBridge.Core.Entities;

using MicBridge.Core.Exceptions;

/// <summary>
/// 32 slotluk ses tahtası (Soundboard) matrisinde yer alan tek bir slotu temsil eder.
/// </summary>
public class SoundboardSlot : BaseEntity
{
    private int _slotNumber = 1;
    private string? _hotkeyChord;
    private float _volume = 1.0f;

    /// <summary>
    /// Slot numarası (1 ile 32 arasında olmalıdır).
    /// </summary>
    public int SlotNumber
    {
        get => _slotNumber;
        set
        {
            if (value < 1 || value > 32)
                throw new EntityValidationException("Slot numarası 1 ile 32 arasında olmalıdır.", nameof(SlotNumber));

            _slotNumber = value;
        }
    }

    /// <summary>
    /// Slota atanan ses parçasının kimliği (boş ise null).
    /// </summary>
    public int? AudioTrackId { get; set; }

    /// <summary>
    /// Slota atanan ses parçası navigasyon özelliği.
    /// </summary>
    public AudioTrack? AudioTrack { get; set; }

    /// <summary>
    /// Slotu tetikleyen klavye kısayolu (örn: "Ctrl+F1", en fazla 30 karakter).
    /// </summary>
    public string? HotkeyChord
    {
        get => _hotkeyChord;
        set
        {
            if (value != null && value.Length > 30)
                throw new EntityValidationException("Kısayol tuş kombinasyonu en fazla 30 karakter olabilir.", nameof(HotkeyChord));

            _hotkeyChord = value;
        }
    }

    /// <summary>
    /// Slot ses seviyesi (0.0 ile 1.0 arasında olmalıdır).
    /// </summary>
    public float Volume
    {
        get => _volume;
        set
        {
            if (value < 0.0f || value > 1.0f)
                throw new InvalidAudioVolumeException(value);

            _volume = value;
        }
    }

    /// <summary>
    /// Bu ses çalınırken mikrofona ducking (ses kısma) uygulanıp uygulanmayacağı.
    /// </summary>
    public bool TriggersDucking { get; set; }

    /// <summary>
    /// Sesin döngüsel (loop) olarak çalınıp çalınmayacağı.
    /// </summary>
    public bool Loop { get; set; }

    /// <summary>
    /// Slotun bir ses parçasına atanıp atanmadığını belirtir.
    /// </summary>
    public bool IsAssigned => AudioTrackId != null;

    public SoundboardSlot()
    {
    }

    public SoundboardSlot(int slotNumber)
    {
        SlotNumber = slotNumber;
    }

    public override string GetSummary() =>
        $"Slot {SlotNumber}: {(IsAssigned ? (AudioTrack?.Title ?? $"Ses #{AudioTrackId}") : "Boş")} (Ses Seviyesi: %{Volume * 100:0})";
}
