using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseFinanceResponse(ulong Id, ulong PhaseId, decimal? Revenue, decimal? ActualCost,
    decimal? ReceivedAmount, decimal? PaidAmount, string Currency, DateTime RecordedAt, ulong CreatedByUserId, string? Notes)
{
    public long ProjectRevision { get; init; }
    public Guid? ChangeSetId { get; init; }
    public ProjectFinanceUpdateOrigin UpdateOrigin { get; init; }
    public DateOnly? ReceiptDate { get; init; }
    public string? CashMonth { get; init; }
    public decimal? Profit => Revenue - ActualCost;
    public decimal? NetCashFlow => ReceivedAmount - PaidAmount;
    public static ProjectPhaseFinanceResponse From(ProjectPhaseFinance f, string? currency = null) =>
        new(f.Id, f.PhaseId, f.RecognizedRevenueCumulative, f.ActualCostCumulative, f.ReceivedAmountCumulative,
            f.PaidCostCumulative, f.Currency, f.RecordedAt, f.CreatedByUserId, f.Notes)
        {
            ReceiptDate = f.ReceiptDate,
            ProjectRevision = f.ProjectRevision,
            ChangeSetId = f.ChangeSetId,
            UpdateOrigin = f.UpdateOrigin,
            CashMonth = f.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH ? f.ReportDate.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture) : null
        };
}
