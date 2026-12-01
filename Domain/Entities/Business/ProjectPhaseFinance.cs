using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class ProjectPhaseFinance : BaseEntity
{
    public ulong PhaseId { get; set; }
    public decimal? AllocatedValue { get; set; }
    public decimal? BudgetCost { get; set; }
    public decimal? ActualCostCumulative { get; set; }
    public decimal? EstimatedRemainingCost { get; set; }
    public decimal? AcceptedAmountCumulative { get; set; }
    public decimal? RecognizedRevenueCumulative { get; set; }
    public decimal? ReceivedAmountCumulative { get; set; }
    public decimal? PaidCostCumulative { get; set; }
    public DateOnly? ExpectedPaymentDate { get; set; }
    public decimal? ExpectedPaymentAmount { get; set; }
    public DateTime RecordedAt { get; set; }
    public ulong CreatedByUserId { get; set; }
    public string? Notes { get; set; }

    public ProjectPhase Phase { get; set; } = null!;
    public ApplicationUser CreatedByUser { get; set; } = null!;
}
