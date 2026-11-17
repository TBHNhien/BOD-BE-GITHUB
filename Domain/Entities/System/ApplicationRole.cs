using Domain.Entities.Base;
using Microsoft.AspNetCore.Identity;

namespace Domain.Entities.System;

[Serializable]
public class ApplicationRole : IdentityRole<ulong>, IModificationAuditedEntity
{
    public virtual IList<ApplicationUserRole> UserRoles { get; set; } = [];
    public IList<UserGroupRole> UserGroupRoles { get; set; } = [];
    public virtual ICollection<RolePolicy> RolePolicies { get; set; } = new List<RolePolicy>();

    public ApplicationUser? Creator { get; set; }
    public ApplicationUser? LastModifier { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public string? Code { get; set; }
    public bool IsActive { get; set; }

}