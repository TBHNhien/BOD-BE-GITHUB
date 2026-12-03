using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;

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
    public ProjectFinanceUpdateOrigin UpdateOrigin { get; init; }
    public long ProjectRevision { get; init; }
    public Guid? ChangeSetId { get; init; }
    public ulong? SourceAcceptanceId { get; init; }
    public ulong? SourceAddendumId { get; init; }
    public DateTime? LastManualUpdatedAt { get; init; }
    public ulong? LastManualUpdatedByUserId { get; init; }
    public string? ExpectedPaymentCondition { get; init; }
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
        finance.ExpectedPaymentAmount, finance.Currency, finance.RecordedAt, finance.CreatedByUserId, finance.Notes)
        { UpdateOrigin = finance.UpdateOrigin, ProjectRevision = finance.ProjectRevision, ChangeSetId = finance.ChangeSetId,
            SourceAcceptanceId = finance.SourceAcceptanceId, SourceAddendumId = finance.SourceAddendumId,
            LastManualUpdatedAt = finance.LastManualUpdatedAt, LastManualUpdatedByUserId = finance.LastManualUpdatedByUserId,
            ExpectedPaymentCondition = finance.ExpectedPaymentCondition };
}
