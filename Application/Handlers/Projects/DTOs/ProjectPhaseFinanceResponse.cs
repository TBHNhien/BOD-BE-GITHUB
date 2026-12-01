using System.Text.Json.Serialization;
using Domain.Entities.Business;

namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseFinanceResponse(
    ulong Id,
    ulong PhaseId,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? AllocatedValue,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? BudgetCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ActualCostCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? EstimatedRemainingCost,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? AcceptedAmountCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? RecognizedRevenueCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ReceivedAmountCumulative,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? PaidCostCumulative,
    DateOnly? ExpectedPaymentDate,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? ExpectedPaymentAmount,
    string? Currency,
    DateTime RecordedAt,
    ulong CreatedByUserId,
    string? Notes)
{
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? PlannedPnL => AllocatedValue - BudgetCost;
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? ActualPnL => RecognizedRevenueCumulative - ActualCostCumulative;
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? ForecastPnL => AllocatedValue - ActualCostCumulative - EstimatedRemainingCost;
    public decimal? BudgetUsagePercent => BudgetCost is > 0 && ActualCostCumulative.HasValue
        ? Math.Round(ActualCostCumulative.Value / BudgetCost.Value * 100m, 2, MidpointRounding.AwayFromZero)
        : null;
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? NetCashFlow => ReceivedAmountCumulative - PaidCostCumulative;

    public static ProjectPhaseFinanceResponse From(ProjectPhaseFinance finance, string? currency) => new(
        finance.Id, finance.PhaseId, finance.AllocatedValue, finance.BudgetCost, finance.ActualCostCumulative,
        finance.EstimatedRemainingCost, finance.AcceptedAmountCumulative, finance.RecognizedRevenueCumulative,
        finance.ReceivedAmountCumulative, finance.PaidCostCumulative, finance.ExpectedPaymentDate,
        finance.ExpectedPaymentAmount, currency, finance.RecordedAt, finance.CreatedByUserId, finance.Notes);
}
