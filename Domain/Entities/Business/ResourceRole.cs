using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class ResourceRole : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal DefaultUnitCost { get; set; }
    public string Currency { get; set; } = "VND";
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public IList<ProjectResource> ProjectResources { get; set; } = [];
}
