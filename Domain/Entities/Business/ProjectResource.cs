using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class ProjectResource : ModificationAuditedEntity
{
    public ulong ProjectId { get; set; }
    public ulong ResourceRoleId { get; set; }
    public int Quantity { get; set; }
    public decimal? UnitCostOverride { get; set; }
    public string? Notes { get; set; }

    public Project Project { get; set; } = null!;
    public ResourceRole ResourceRole { get; set; } = null!;
}
