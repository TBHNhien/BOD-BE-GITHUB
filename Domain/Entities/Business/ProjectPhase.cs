using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectPhase : ModificationAuditedEntity
{
    public ulong ProjectId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Sequence { get; set; }
    public ProjectPhaseStatus Status { get; set; }
    public ProjectPhasePaymentStatus? PaymentStatus { get; set; }
    public decimal? ProgressPercent { get; set; }
    public decimal? PlannedProgressPercent { get; set; }
    // False for existing rows; switch only after an explicit net receipt entry.
    public bool UsesReceiptFinance { get; set; }
    public bool IsGeneralFinance { get; set; }
    public decimal? AllocatedValue { get; set; }
    public decimal? TaxAmount { get; set; }
    public DateOnly? ExpectedAcceptanceDate { get; set; }
    public DateOnly? ExpectedPaymentDate { get; set; }
    public decimal? ExpectedPaymentAmount { get; set; }
    public string? ExpectedPaymentCondition { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? ActualStartDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public DateOnly? ActualAcceptanceDate { get; set; }
    public DateOnly? AcceptedDate { get; set; }
    public string? Notes { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? BlockerSummary { get; set; }
    public string? NextAction { get; set; }
    public DateOnly? NextActionDueDate { get; set; }
    public DateTime? SituationUpdatedAt { get; set; }
    public ulong? SituationUpdatedByUserId { get; set; }

    public Project Project { get; set; } = null!;
    public IList<ProjectMilestone> Milestones { get; set; } = [];
    public IList<ProjectPhaseFinance> Finances { get; set; } = [];
    public IList<ProjectPhaseProgress> ProgressReports { get; set; } = [];
}
