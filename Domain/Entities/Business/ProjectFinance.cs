using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectFinance : BaseEntity
{
    public ulong ProjectId { get; set; }
    public decimal ContractRevenue { get; set; }
    public decimal? BudgetCost { get; set; }
    public decimal? ActualCostCumulative { get; set; }
    public decimal? EstimatedRemainingCost { get; set; }
    public decimal? ForecastPnL { get; set; }
    public decimal? AcceptedAmountCumulative { get; set; }
    public decimal? RecognizedRevenueCumulative { get; set; }
    public decimal? ReceivedAmountCumulative { get; set; }
    public decimal? PaidCostCumulative { get; set; }
    public ProjectFinanceSnapshotSource SnapshotSource { get; set; } = ProjectFinanceSnapshotSource.LEGACY_MANUAL;
    public string Currency { get; set; } = "VND";
    public string? Notes { get; set; }
    public ulong CreatedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }

    public Project Project { get; set; } = null!;
    public ApplicationUser CreatedByUser { get; set; } = null!;
}
