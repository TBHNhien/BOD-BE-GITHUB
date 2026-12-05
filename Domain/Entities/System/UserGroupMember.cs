using Domain.Entities.Base;

namespace Domain.Entities.System;

public class UserGroupMember : CreationAuditedEntity
{
    public ulong UserGroupId { get; set; }
    public ulong UserId { get; set; }

    public UserGroup? UserGroup { get; set; }
    public ApplicationUser? User { get; set; }

    public ApplicationUser? Creator { get; set; }
}