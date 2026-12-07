using System.ComponentModel.DataAnnotations.Schema;
using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class ProjectPhaseFinance : BaseEntity
{
    public ulong ProjectId { get; set; }
    public string Currency { get; set; } = "VND";
    public Domain.Enums.ProjectFinanceUpdateOrigin UpdateOrigin { get; set; }
    public Guid? ChangeSetId { get; set; }
    public long ProjectRevision { get; set; }
    public DateOnly ReportDate { get; set; }
    public DateOnly? ReceiptDate { get; set; }
    public string[] ChangedFields { get; set; } = [];
    public DateTime? LastManualUpdatedAt { get; set; }
    public ulong? LastManualUpdatedByUserId { get; set; }
    public ulong PhaseId { get; set; }
    public decimal? BudgetCost { get; set; }
    public decimal? ActualCostCumulative { get; set; }
    public decimal? EstimatedRemainingCost { get; set; }
    public decimal? RecognizedRevenueCumulative { get; set; }
    public decimal? ReceivedAmountCumulative { get; set; }
    public decimal? PaidCostCumulative { get; set; }
    public DateTime RecordedAt { get; set; }
    public ulong CreatedByUserId { get; set; }
    public string? Notes { get; set; }

    [NotMapped] public Dictionary<string, DateOnly?> SourceDates { get; set; } = [];
    public ProjectPhase Phase { get; set; } = null!;
    public ApplicationUser CreatedByUser { get; set; } = null!;
}
