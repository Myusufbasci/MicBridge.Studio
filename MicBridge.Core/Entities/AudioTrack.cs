using System;
using System.Collections.Generic;
using System.Linq;
using MicBridge.Core.Exceptions;

namespace MicBridge.Core.Entities;

/// <summary>
/// Represents an audio clip registered in the MicBridge Studio library.
/// </summary>
public class AudioTrack : BaseEntity
{
    private string _title = string.Empty;
    private string _filePath = string.Empty;
    private double _durationSeconds;
    private double _fileSizeKb;
    private string _format = "WAV";
    private string _tags = string.Empty;
    private int _playCount;
    private float _defaultVolume = 1.0f;

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(Title), "Audio track title cannot be empty.");
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 150)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(Title), "Audio track title cannot exceed 150 characters.");
            }

            _title = trimmed;
        }
    }

    public string FilePath
    {
        get => _filePath;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(FilePath), "Audio file path cannot be empty.");
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 500)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(FilePath), "Audio file path cannot exceed 500 characters.");
            }

            _filePath = trimmed;
        }
    }

    public double DurationSeconds
    {
        get => _durationSeconds;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(DurationSeconds), "Duration cannot be negative.");
            }

            _durationSeconds = value;
        }
    }

    public double FileSizeKb
    {
        get => _fileSizeKb;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(FileSizeKb), "File size cannot be negative.");
            }

            _fileSizeKb = value;
        }
    }

    public string Format
    {
        get => _format;
        set
        {
            var trimmed = value?.Trim().TrimStart('.').ToUpperInvariant();
            _format = string.IsNullOrEmpty(trimmed) ? "WAV" : trimmed;
        }
    }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public string Tags
    {
        get => _tags;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length > 400)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(Tags), "Tags cannot exceed 400 characters.");
            }

            _tags = trimmed;
        }
    }

    public int PlayCount
    {
        get => _playCount;
        set
        {
            if (value < 0)
            {
                throw new EntityValidationException(nameof(AudioTrack), nameof(PlayCount), "Play count cannot be negative.");
            }

            _playCount = value;
        }
    }

    /// <summary>
    /// Normalized default playback volume in [0.0, 1.0].
    /// </summary>
    public float DefaultVolume
    {
        get => _defaultVolume;
        set
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f || value > 1.0f)
            {
                throw new InvalidAudioVolumeException(value);
            }

            _defaultVolume = value;
        }
    }

    public ICollection<SoundboardSlot> SoundboardSlots { get; set; } = new List<SoundboardSlot>();

    /// <summary>
    /// Parses the stored comma- or whitespace-separated tag list into normalized tags.
    /// </summary>
    public IReadOnlyList<string> GetTagList()
    {
        if (string.IsNullOrWhiteSpace(_tags))
        {
            return Array.Empty<string>();
        }

        return _tags
            .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public override string GetSummary()
    {
        return $"Track #{Id}: {Title} [{Format}, {DurationSeconds:0.0}s, Plays={PlayCount}]";
    }
}
