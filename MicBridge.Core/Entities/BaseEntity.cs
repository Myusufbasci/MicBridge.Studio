using System;

namespace MicBridge.Core.Entities;

/// <summary>
/// Abstract base entity providing identity, audit timestamps, soft-active flag,
/// and a polymorphic summary contract for all domain models.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Marks this entity as modified at the current UTC timestamp.
    /// </summary>
    public void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Returns a human-readable summary of this domain entity (overridden polymorphically).
    /// </summary>
    public virtual string GetSummary()
    {
        return $"[{GetType().Name} #{Id}] Active={IsActive}";
    }

    public override string ToString() => GetSummary();
}
