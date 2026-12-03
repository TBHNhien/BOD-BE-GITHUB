using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectSowVersion : DeletionAuditedEntity
{
    public ulong ProjectId { get; set; }
    public ulong SowId { get; set; }
    public int VersionNumber { get; set; }
    public ulong? PreviousVersionId { get; set; }
    public ulong? BasisAddendumId { get; set; }
    public string Name { get; set; } = "";
    public string? Summary { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ProjectSowVersionStatus Status { get; set; }
    public string ScopeText { get; set; } = "";
    public string? OutOfScopeText { get; set; }
    public string DeliverablesText { get; set; } = "";
    public string AcceptanceCriteriaText { get; set; } = "";
    public string? CustomerResponsibilitiesText { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public ProjectConfirmationMethod? ConfirmationMethod { get; set; }
    public DateOnly? ConfirmationDate { get; set; }
    public string? ConfirmationDescription { get; set; }
    public DateOnly? SignedDate { get; set; }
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
    public ProjectSow Sow { get; set; } = null!;
    public IList<ProjectSowVersionPhase> Phases { get; set; } = [];
    public IList<ProjectSowVersionFile> Files { get; set; } = [];
}
