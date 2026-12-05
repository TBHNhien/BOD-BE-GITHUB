using Domain.Entities.Base;

namespace Domain.Entities.System;

public class Notification : DeletionAuditedEntity
{
    public ulong? RecipientId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string? TargetUrl { get; set; }

    public ApplicationUser? Recipient { get; set; }
    public ApplicationUser? Creator { get; set; }
}