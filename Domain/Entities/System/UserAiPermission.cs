using Domain.Entities.Base;

namespace Domain.Entities.System;

public class UserAiPermission : CreationAuditedEntity
{
    public ulong UserId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;

    public virtual ApplicationUser? User { get; set; }
}
