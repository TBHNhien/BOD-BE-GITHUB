using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectAcceptance : DeletionAuditedEntity
{
    public ulong ProjectId { get; set; }
    public string? Number { get; set; }
    public string? NormalizedNumber { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectDocumentStatus Status { get; set; }
    public DateOnly? AcceptanceDate { get; set; }
    public DateOnly? SignedDate { get; set; }
    public string ResultSummary { get; set; } = "";
    public string? OpenIssues { get; set; }
    public decimal? ReportedCumulativeAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public ulong? ReplacesAcceptanceId { get; set; }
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
    public IList<ProjectAcceptancePhase> Phases { get; set; } = [];
    public IList<ProjectAcceptanceAddendum> Addenda { get; set; } = [];
    public IList<ProjectAcceptanceFile> Files { get; set; } = [];
}
