using Domain.Entities.Base;

namespace Domain.Entities.System;

public class UserGroupRole : CreationAuditedEntity
{
    public ulong UserGroupId { get; set; }
    public ulong RoleId { get; set; }

    public UserGroup? UserGroup { get; set; }
    public ApplicationRole? Role { get; set; }

    public ApplicationUser? Creator { get; set; }
}