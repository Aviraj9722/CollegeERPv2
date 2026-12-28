using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

public enum AuditAction
{
    [Display(Name = "Created")] Created,
    [Display(Name = "Updated")] Updated,
    [Display(Name = "Activated")] Activated,
    [Display(Name = "Deactivated")] Deactivated,
    [Display(Name = "Password changed")] PasswordChanged,
    [Display(Name = "Viewed")] Viewed,
    [Display(Name = "Deleted")] Deleted,
    [Display(Name = "Exported")] Exported
}

// Written by AppDbContext in the same save as the change. Never edited or deleted.
public sealed class AuditEntry
{
    public long Id { get; init; }

    // Null for changes to a platform admin.
    public Guid? InstitutionId { get; init; }

    // Null when nobody was signed in, for example in the setup command.
    [MaxLength(450)] public string? ActorId { get; init; }
    public AuditAction Action { get; init; }
    [MaxLength(100)] public required string Entity { get; init; }
    [MaxLength(450)] public required string EntityId { get; init; }

    // JSON: field name to old and new value.
    public required string Changes { get; init; }
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
}

public sealed record AuditChange(string? Old, string? New);

public sealed record HistoryItem(
    DateTime Time, string? Actor, AuditAction Action, IReadOnlyDictionary<string, AuditChange> Changes);

public sealed record HistoryPage(string Name, string BackUrl, IReadOnlyList<HistoryItem> Items);
