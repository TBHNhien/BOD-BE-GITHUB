using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public record ProjectFinanceSummaryResponse(decimal? ContractRevenue, decimal? BudgetCost, decimal? ActualCostCumulative,
    decimal? EstimatedRemainingCost, decimal? ForecastPnL, string Currency, DateTime? RecordedAt,
    ProjectFinanceSnapshotSource SnapshotSource, decimal? RecognizedRevenueCumulative,
    decimal? ReceivedAmountCumulative, decimal? PaidCostCumulative)
{
    public DateOnly ReportDate { get; init; }
    public ProjectFinanceUpdateOrigin UpdateOrigin { get; init; }
    public Guid? ChangeSetId { get; init; }
    public long ProjectRevision { get; init; }
    public DateOnly? TermsAsOfDate { get; init; }
    public Dictionary<string, int> KnownPhaseCounts { get; init; } = [];
    public Dictionary<string, int> ExpectedPhaseCounts { get; init; } = [];
    public Dictionary<string, DateOnly?> SourceDates { get; init; } = [];
    public decimal? PlannedPnL => ContractRevenue - BudgetCost;
    public decimal? ActualPnL => RecognizedRevenueCumulative - ActualCostCumulative;
    public decimal? NetCashFlow => ReceivedAmountCumulative - PaidCostCumulative;
    public decimal? ProfitMarginPercent => RecognizedRevenueCumulative > 0 ? ActualPnL / RecognizedRevenueCumulative * 100 : null;
    public decimal? BudgetUsagePercent => BudgetCost > 0 ? ActualCostCumulative / BudgetCost * 100 : null;
    public bool IsComplete => RecognizedRevenueCumulative.HasValue && ActualCostCumulative.HasValue && ReceivedAmountCumulative.HasValue && PaidCostCumulative.HasValue &&
        new[] { "recognizedRevenueCumulative", "actualCostCumulative", "receivedAmountCumulative", "paidCostCumulative" }
            .All(key => !ExpectedPhaseCounts.TryGetValue(key, out var expected) || KnownPhaseCounts.GetValueOrDefault(key) == expected);
}
public record ProjectFinanceResponse(ulong? Id, ulong ProjectId, decimal? ContractRevenue, decimal? BudgetCost,
    decimal? ActualCostCumulative, decimal? EstimatedRemainingCost, decimal? ForecastPnL, string Currency,
    string? Notes, ulong? CreatedByUserId, string? CreatedByName, DateTime? RecordedAt, ProjectFinanceSnapshotSource SnapshotSource,
    decimal? RecognizedRevenueCumulative, decimal? ReceivedAmountCumulative, decimal? PaidCostCumulative)
    : ProjectFinanceSummaryResponse(ContractRevenue, BudgetCost, ActualCostCumulative, EstimatedRemainingCost,
        ForecastPnL, Currency, RecordedAt, SnapshotSource, RecognizedRevenueCumulative, ReceivedAmountCumulative, PaidCostCumulative)
{
    public bool IsProjection => Id == null;
    public static ProjectFinanceResponse From(ProjectFinance f) => new(f.Id == 0 ? null : f.Id, f.ProjectId, f.ContractRevenue, f.BudgetCost,
        f.ActualCostCumulative, f.EstimatedRemainingCost, f.ForecastPnL, f.Currency, f.Notes, f.CreatedByUserId == 0 ? null : f.CreatedByUserId, null,
        f.RecordedAt == default ? null : f.RecordedAt, f.SnapshotSource, f.RecognizedRevenueCumulative, f.ReceivedAmountCumulative, f.PaidCostCumulative)
    {
        ReportDate = f.ReportDate,
        UpdateOrigin = f.UpdateOrigin,
        ChangeSetId = f.ChangeSetId,
        ProjectRevision = f.ProjectRevision,
        TermsAsOfDate = f.TermsAsOfDate,
        KnownPhaseCounts = f.KnownPhaseCounts,
        ExpectedPhaseCounts = f.ExpectedPhaseCounts,
        SourceDates = f.SourceDates.Count > 0 ? f.SourceDates : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, DateOnly?>>(f.SourceDatesJson) ?? []
    };
}
