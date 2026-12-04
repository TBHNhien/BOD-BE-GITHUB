using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectContract : ModificationAuditedEntity
{
    public string ContractNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? ContractValue { get; set; }
    public decimal? TaxAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public ProjectContractStatus Status { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public ulong? OwnerUserId { get; set; }
    public IList<ProjectContractValueReport> ValueReports { get; set; } = [];

    public Project Project { get; set; } = null!;

}
