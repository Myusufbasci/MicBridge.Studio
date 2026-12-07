using System.Text.RegularExpressions;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;

namespace MicBridge.Core.Entities;

/// <summary>
/// Represents one of the 12 Stream Deck-style soundboard pads (4x3 grid, hotkeys F1-F12).
/// Slots 1..3 may also be linked to Mobile Favorites (Triangle, Square, Star).
/// </summary>
public class SoundboardSlot : BaseEntity
{
    public const int MinSlotNumber = 1;
    public const int MaxSlotNumber = 12;
    public const int MinMobileFavoriteRank = 1;
    public const int MaxMobileFavoriteRank = 3;

    private static readonly Regex HexColorPattern = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    private int _slotNumber = MinSlotNumber;
    private string? _customLabel;
    private string _hotkeyChord = "F1";
    private float _volume = 1.0f;
    private string? _accentColorHex;
    private int? _mobileFavoriteRank;

    public int SlotNumber
    {
        get => _slotNumber;
        set
        {
            if (value < MinSlotNumber || value > MaxSlotNumber)
            {
                throw new EntityValidationException(
                    nameof(SoundboardSlot),
                    nameof(SlotNumber),
                    $"Slot number must be between {MinSlotNumber} and {MaxSlotNumber} (got {value}).");
            }

            _slotNumber = value;
        }
    }

    public int? AudioTrackId { get; set; }

    public AudioTrack? AudioTrack { get; set; }

    public string? CustomLabel
    {
        get => _customLabel;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _customLabel = null;
                return;
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 60)
            {
                throw new EntityValidationException(
                    nameof(SoundboardSlot),
                    nameof(CustomLabel),
                    "Custom slot label cannot exceed 60 characters.");
            }

            _customLabel = trimmed;
        }
    }

    public string HotkeyChord
    {
        get => _hotkeyChord;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length > 32)
            {
                throw new EntityValidationException(
                    nameof(SoundboardSlot),
                    nameof(HotkeyChord),
                    "Hotkey chord cannot exceed 32 characters.");
            }

            _hotkeyChord = trimmed;
        }
    }

    /// <summary>
    /// Normalized slot playback volume in [0.0, 1.0].
    /// </summary>
    public float Volume
    {
        get => _volume;
        set
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f || value > 1.0f)
            {
                throw new InvalidAudioVolumeException(value);
            }

            _volume = value;
        }
    }

    public bool TriggersDucking { get; set; }

    public bool Loop { get; set; }

    /// <summary>
    /// Optional per-slot accent hex override (#RRGGBB). Falls back to category color or studio accent when null.
    /// </summary>
    public string? AccentColorHex
    {
        get => _accentColorHex;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _accentColorHex = null;
                return;
            }

            var trimmed = value.Trim().ToUpperInvariant();
            if (!HexColorPattern.IsMatch(trimmed))
            {
                throw new EntityValidationException(
                    nameof(SoundboardSlot),
                    nameof(AccentColorHex),
                    $"Invalid hex color '{value}'. Expected format '#RRGGBB'.");
            }

            _accentColorHex = trimmed;
        }
    }

    /// <summary>
    /// Optional mobile quick-favorite rank (1 = Triangle, 2 = Square, 3 = Star) for Android notification/pad sync.
    /// </summary>
    public int? MobileFavoriteRank
    {
        get => _mobileFavoriteRank;
        set
        {
            if (value.HasValue && (value.Value < MinMobileFavoriteRank || value.Value > MaxMobileFavoriteRank))
            {
                throw new EntityValidationException(
                    nameof(SoundboardSlot),
                    nameof(MobileFavoriteRank),
                    $"Mobile favorite rank must be null or between {MinMobileFavoriteRank} and {MaxMobileFavoriteRank} (got {value.Value}).");
            }

            _mobileFavoriteRank = value;
        }
    }

    public MobileFavoriteShape MobileFavoriteShape => _mobileFavoriteRank switch
    {
        1 => MobileFavoriteShape.Triangle,
        2 => MobileFavoriteShape.Square,
        3 => MobileFavoriteShape.Star,
        _ => MobileFavoriteShape.None
    };

    public bool IsAssigned => AudioTrackId.HasValue;

    public string DisplayLabel =>
        !string.IsNullOrWhiteSpace(_customLabel)
            ? _customLabel!
            : AudioTrack?.Title ?? $"Slot {SlotNumber}";

    public override string GetSummary()
    {
        var fav = MobileFavoriteShape == MobileFavoriteShape.None ? string.Empty : $", MobileFav={MobileFavoriteShape}";
        var state = IsAssigned ? DisplayLabel : "Empty";
        return $"Slot #{SlotNumber} ({HotkeyChord}): {state} [Vol={Volume:P0}{fav}]";
    }
}
