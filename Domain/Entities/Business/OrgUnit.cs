using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class OrgUnit : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public ulong? ParentId { get; set; }
    public int Headcount { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public OrgUnit? Parent { get; set; }
    public IList<OrgUnit> Children { get; set; } = [];
}
