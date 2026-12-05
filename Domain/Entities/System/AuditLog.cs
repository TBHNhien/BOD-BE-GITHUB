using Domain.Entities.Base;

namespace Domain.Entities.System;

/// <summary>
/// Append-only at the application layer.
/// </summary>
public class AuditLog : CreationAuditedEntity
{
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public Guid ChangeSetId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public ApplicationUser? Creator { get; set; }
}
