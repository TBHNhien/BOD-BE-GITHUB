using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectContract : ModificationAuditedEntity
{
    public string ContractNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal ContractValue { get; set; }
    public decimal? TaxAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public ProjectContractStatus Status { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? OurSignerName { get; set; }
    public string? OurSignerTitle { get; set; }
    public string? CustomerSignerName { get; set; }
    public string? CustomerSignerTitle { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public ulong? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? LastCorrectionReason { get; set; }
    public IList<ProjectContractAddendum> Addenda { get; set; } = [];
    public IList<ProjectContractFile> Files { get; set; } = [];

    public Project Project { get; set; } = null!;

    public bool IsValidOn(DateOnly date) =>
        Status is ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE &&
        SignedDate is { } signedDate && signedDate <= date &&
        (ExpiryDate == null || ExpiryDate >= date) &&
        (EffectiveDate == null || EffectiveDate >= signedDate) &&
        (Status != ProjectContractStatus.EFFECTIVE || EffectiveDate is { } effectiveDate && effectiveDate <= date);
}
