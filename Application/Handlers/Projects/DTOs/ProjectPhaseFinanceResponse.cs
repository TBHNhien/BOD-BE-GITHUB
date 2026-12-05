using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseFinanceResponse(ulong Id, ulong PhaseId, decimal? BudgetCost, decimal? ActualCostCumulative,
    decimal? EstimatedRemainingCost, decimal? RecognizedRevenueCumulative, decimal? ReceivedAmountCumulative,
    decimal? PaidCostCumulative, string Currency, DateOnly ReportDate, DateTime RecordedAt, ulong CreatedByUserId, string? Notes)
{
    public bool IsProjection => SourceDates.Count > 0;
    public ProjectFinanceUpdateOrigin UpdateOrigin { get; init; }
    public long ProjectRevision { get; init; }
    public Guid? ChangeSetId { get; init; }
    public DateTime? LastManualUpdatedAt { get; init; }
    public Dictionary<string, DateOnly?> SourceDates { get; init; } = [];
    public string[] ChangedFields { get; init; } = [];
    public decimal? ActualPnL => RecognizedRevenueCumulative - ActualCostCumulative;
    public decimal? NetCashFlow => ReceivedAmountCumulative - PaidCostCumulative;
    public decimal? BudgetUsagePercent => BudgetCost > 0 ? ActualCostCumulative / BudgetCost * 100 : null;
    public static ProjectPhaseFinanceResponse From(ProjectPhaseFinance f, string? currency = null) =>
        new(f.Id, f.PhaseId, f.BudgetCost, f.ActualCostCumulative, f.EstimatedRemainingCost,
            f.RecognizedRevenueCumulative, f.ReceivedAmountCumulative, f.PaidCostCumulative, f.Currency,
            f.ReportDate, f.RecordedAt, f.CreatedByUserId, f.Notes)
        {
            UpdateOrigin = f.UpdateOrigin,
            ProjectRevision = f.ProjectRevision,
            ChangeSetId = f.ChangeSetId,
            LastManualUpdatedAt = f.LastManualUpdatedAt,
            SourceDates = f.SourceDates,
            ChangedFields = f.ChangedFields
        };
}
