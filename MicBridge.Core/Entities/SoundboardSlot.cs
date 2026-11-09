namespace MicBridge.Core.Entities;

using MicBridge.Core.Exceptions;

/// <summary>
/// Üç favori sesten birini (telefon uygulamasındaki 3 tuşun karşılığı) temsil eden soundboard slotu.
/// </summary>
public class SoundboardSlot : BaseEntity
{
    /// <summary>Favori slot sayısı; slot numaraları 1 ile bu değer arasındadır.</summary>
    public const int MaxSlotNumber = 3;

    private int _slotNumber = 1;
    private string? _hotkeyChord;
    private float _volume = 1.0f;

    /// <summary>
    /// Slot numarası (1 ile <see cref="MaxSlotNumber"/> arasında olmalıdır).
    /// </summary>
    public int SlotNumber
    {
        get => _slotNumber;
        set
        {
            if (value < 1 || value > MaxSlotNumber)
                throw new EntityValidationException($"Favori numarası 1 ile {MaxSlotNumber} arasında olmalıdır.", nameof(SlotNumber));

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

    /// <summary>Favorinin genel kısayol tuşu (örn. "Ctrl+Alt+1").</summary>
    public static string DefaultHotkeyFor(int slotNumber) => $"Ctrl+Alt+{slotNumber}";

    public override string GetSummary() =>
        $"Favori {SlotNumber}: {(IsAssigned ? (AudioTrack?.Title ?? $"Ses #{AudioTrackId}") : "Boş")} (Ses Seviyesi: %{Volume * 100:0})";
}
