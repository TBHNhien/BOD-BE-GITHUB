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
    public decimal ProgressPercent { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? ActualStartDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public DateOnly? AcceptedDate { get; set; }
    public string? Notes { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? BlockerSummary { get; set; }
    public string? NextAction { get; set; }
    public DateOnly? NextActionDueDate { get; set; }
    public DateTime? SituationUpdatedAt { get; set; }
    public ulong? SituationUpdatedByUserId { get; set; }
    public ulong? FinalAcceptanceId { get; set; }

    public Project Project { get; set; } = null!;
    public IList<ProjectPhaseFinance> Finances { get; set; } = [];
}
