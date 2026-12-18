using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class Industry : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public IList<ProjectIndustry> ProjectIndustries { get; set; } = [];
    public IList<ProductIndustry> ProductIndustries { get; set; } = [];
    public IList<PartnerIndustry> PartnerIndustries { get; set; } = [];
    public IList<CrmLeadIndustry> CrmLeadIndustries { get; set; } = [];
}
