using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectContractAddendum : DeletionAuditedEntity
{
    public ulong ProjectId { get; set; }
    public string? Number { get; set; }
    public string? NormalizedNumber { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectDocumentStatus Status { get; set; }
    public DateOnly? SignedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public int ApplicationOrder { get; set; }
    public bool AffectsScope { get; set; }
    public bool AffectsValue { get; set; }
    public bool AffectsTax { get; set; }
    public bool AffectsSchedule { get; set; }
    public bool AffectsPaymentTerms { get; set; }
    public bool AffectsOther { get; set; }
    public string ChangeSummary { get; set; } = "";
    public decimal ValueDelta { get; set; }
    public decimal? TaxDelta { get; set; }
    public DateOnly? NewExpiryDate { get; set; }
    public string? NewPaymentTerms { get; set; }
    public ProjectDocumentScope AffectedScope { get; set; }
    public ulong? ReplacesAddendumId { get; set; }
    public string? OurSignerName { get; set; }
    public string? OurSignerTitle { get; set; }
    public string? CustomerSignerName { get; set; }
    public string? CustomerSignerTitle { get; set; }
    public string? MissingSignedCopyReason { get; set; }
    public ulong? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? VoidReason { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public DateTime? VoidedAt { get; set; }
    public ProjectContract Contract { get; set; } = null!;
    public IList<ProjectContractAddendumPhase> Phases { get; set; } = [];
    public IList<ProjectAddendumFile> Files { get; set; } = [];
}
