using Domain.Entities.Base;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.System;

public class AuditLog : CreationAuditedEntity
{
    public string Action { get; set; } = string.Empty;
    public string EntityTable { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public Guid ChangeSetId { get; set; }
    public ApplicationUser? Creator { get; set; }
}