using System.Text.Json.Serialization;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public record ProjectFinanceSummaryResponse(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal ContractRevenue,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? BudgetCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ActualCostCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? EstimatedRemainingCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ForecastPnL,
    string Currency,
    DateTime RecordedAt,
    ProjectFinanceSnapshotSource SnapshotSource,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? AcceptedAmountCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? RecognizedRevenueCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ReceivedAmountCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? PaidCostCumulative)
{
    public ProjectFinanceUpdateOrigin UpdateOrigin { get; init; }
    public Guid? ChangeSetId { get; init; }
    public long ProjectRevision { get; init; }
    public ulong? SourceAcceptanceId { get; init; }
    public ulong? SourceAddendumId { get; init; }
    public DateOnly? TermsAsOfDate { get; init; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? PlannedPnL => ContractRevenue - BudgetCost;

    public decimal? BudgetUsagePercent =>
        BudgetCost is > 0 && ActualCostCumulative.HasValue
            ? Math.Round(ActualCostCumulative.Value / BudgetCost.Value * 100m, 2, MidpointRounding.AwayFromZero)
            : null;

    public bool? IsComplete => SnapshotSource == ProjectFinanceSnapshotSource.PHASE_ROLLUP
        ? BudgetCost.HasValue && ActualCostCumulative.HasValue && EstimatedRemainingCost.HasValue &&
          AcceptedAmountCumulative.HasValue && RecognizedRevenueCumulative.HasValue &&
          ReceivedAmountCumulative.HasValue && PaidCostCumulative.HasValue
        : null;
}

public record ProjectFinanceResponse(
    ulong Id,
    ulong ProjectId,
    decimal ContractRevenue,
    decimal? BudgetCost,
    decimal? ActualCostCumulative,
    decimal? EstimatedRemainingCost,
    decimal? ForecastPnL,
    string Currency,
    string? Notes,
    ulong CreatedByUserId,
    string? CreatedByName,
    DateTime RecordedAt,
    ProjectFinanceSnapshotSource SnapshotSource,
    decimal? AcceptedAmountCumulative,
    decimal? RecognizedRevenueCumulative,
    decimal? ReceivedAmountCumulative,
    decimal? PaidCostCumulative)
    : ProjectFinanceSummaryResponse(ContractRevenue, BudgetCost, ActualCostCumulative,
        EstimatedRemainingCost, ForecastPnL, Currency, RecordedAt, SnapshotSource, AcceptedAmountCumulative,
        RecognizedRevenueCumulative, ReceivedAmountCumulative, PaidCostCumulative)
{
    public static ProjectFinanceResponse From(Domain.Entities.Business.ProjectFinance f) => new(f.Id, f.ProjectId,
        f.ContractRevenue, f.BudgetCost, f.ActualCostCumulative, f.EstimatedRemainingCost, f.ForecastPnL,
        f.Currency, f.Notes, f.CreatedByUserId, null, f.RecordedAt, f.SnapshotSource, f.AcceptedAmountCumulative,
        f.RecognizedRevenueCumulative, f.ReceivedAmountCumulative, f.PaidCostCumulative)
    { UpdateOrigin = f.UpdateOrigin, ChangeSetId = f.ChangeSetId, ProjectRevision = f.ProjectRevision,
        SourceAcceptanceId = f.SourceAcceptanceId, SourceAddendumId = f.SourceAddendumId, TermsAsOfDate = f.TermsAsOfDate };
}
