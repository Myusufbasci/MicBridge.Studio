using System.Collections.Generic;
using System.Text.RegularExpressions;
using MicBridge.Core.Exceptions;

namespace MicBridge.Core.Entities;

/// <summary>
/// Logical audio category grouping tracks in the library and coloring soundboard pads.
/// </summary>
public class Category : BaseEntity
{
    private static readonly Regex HexColorPattern = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _iconKey = "music";
    private string _colorHex = "#10B981";

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(Category), nameof(Name), "Category name cannot be empty.");
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 80)
            {
                throw new EntityValidationException(nameof(Category), nameof(Name), "Category name cannot exceed 80 characters.");
            }

            _name = trimmed;
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length > 500)
            {
                throw new EntityValidationException(nameof(Category), nameof(Description), "Category description cannot exceed 500 characters.");
            }

            _description = trimmed;
        }
    }

    public string IconKey
    {
        get => _iconKey;
        set
        {
            var trimmed = value?.Trim();
            _iconKey = string.IsNullOrEmpty(trimmed) ? "music" : trimmed;
        }
    }

    public string ColorHex
    {
        get => _colorHex;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(Category), nameof(ColorHex), "Category color hex cannot be empty.");
            }

            var trimmed = value.Trim().ToUpperInvariant();
            if (!HexColorPattern.IsMatch(trimmed))
            {
                throw new EntityValidationException(nameof(Category), nameof(ColorHex), $"Invalid hex color '{value}'. Expected format '#RRGGBB'.");
            }

            _colorHex = trimmed;
        }
    }

    public ICollection<AudioTrack> AudioTracks { get; set; } = new List<AudioTrack>();

    public override string GetSummary()
    {
        return $"Category #{Id}: {Name} ({ColorHex}, {AudioTracks.Count} tracks)";
    }
}
