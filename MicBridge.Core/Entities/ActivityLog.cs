using System;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;

namespace MicBridge.Core.Entities;

/// <summary>
/// Persistent audit log entry recording playback, configuration, and AI events for reporting.
/// </summary>
public class ActivityLog : BaseEntity
{
    private string _description = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public ActivityActionType ActionType { get; set; } = ActivityActionType.System;

    public string Description
    {
        get => _description;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new EntityValidationException(nameof(ActivityLog), nameof(Description), "Activity description cannot be empty.");
            }

            var trimmed = value.Trim();
            if (trimmed.Length > 300)
            {
                throw new EntityValidationException(nameof(ActivityLog), nameof(Description), "Activity description cannot exceed 300 characters.");
            }

            _description = trimmed;
        }
    }

    public string? Details { get; set; }

    public int? RelatedEntityId { get; set; }

    public override string GetSummary()
    {
        return $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {ActionType}: {Description}";
    }
}
