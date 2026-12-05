using Domain.Entities.Base;

namespace Domain.Entities.System;

public class UserGroup : ModificationAuditedEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public IList<UserGroupMember> Members { get; set; } = [];
    public IList<UserGroupRole> GroupRoles { get; set; } = [];

    public ApplicationUser? Creator { get; set; }
    public ApplicationUser? LastModifier { get; set; }
}