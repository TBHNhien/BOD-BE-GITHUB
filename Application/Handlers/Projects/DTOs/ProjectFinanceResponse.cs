using System.Text.Json.Serialization;

namespace Application.Handlers.Projects.DTOs;

public record ProjectFinanceSummaryResponse(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal ContractRevenue,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal BudgetCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal ActualCostCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? EstimatedRemainingCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ForecastPnL,
    string Currency,
    DateTime RecordedAt)
{
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal PlannedPnL => ContractRevenue - BudgetCost;

    public decimal? BudgetUsagePercent =>
        BudgetCost == 0 ? null : Math.Round(ActualCostCumulative / BudgetCost * 100m, 2, MidpointRounding.AwayFromZero);
}

public record ProjectFinanceResponse(
    ulong Id,
    ulong ProjectId,
    decimal ContractRevenue,
    decimal BudgetCost,
    decimal ActualCostCumulative,
    decimal? EstimatedRemainingCost,
    decimal? ForecastPnL,
    string Currency,
    string? Notes,
    ulong CreatedByUserId,
    string? CreatedByName,
    DateTime RecordedAt)
    : ProjectFinanceSummaryResponse(ContractRevenue, BudgetCost, ActualCostCumulative,
        EstimatedRemainingCost, ForecastPnL, Currency, RecordedAt);
