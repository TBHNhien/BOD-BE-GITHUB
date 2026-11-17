using Domain.Entities.Base;

namespace Domain.Entities.System;

public class Policy : ModificationAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Module { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSystemPolicy  { get; set; } = false;

    #region Navigation Properties
    public virtual ICollection<RolePolicy> RolePolicies { get; set; } = new List<RolePolicy>();
    #endregion
}