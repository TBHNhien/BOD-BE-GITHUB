using Domain.Entities.Business;
using Domain.Enums;
using Application.Handlers.Projects.Services;
namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseResponse(ulong Id, ulong ProjectId, string Code, string Name, int Sequence,
    ProjectPhaseStatus Status, decimal? ContractValue, decimal? TaxAmount,
    decimal? Revenue, decimal? ActualCost, decimal? ReceivedAmount, decimal? PaidAmount,
    DateOnly? ActualStartDate, DateOnly? ActualEndDate, DateOnly? AcceptedDate, string? Notes)
{
    public long ProjectRevision { get; init; }
    public DateOnly? ActualAcceptanceDate { get; init; }
    public bool IsGeneralFinance { get; init; }
    public decimal? CollectibleAmount { get; init; }
    public string? PaymentStatus { get; init; }
    public decimal? Profit => Revenue - ActualCost;
    // Net management balance; Project AR sums these balances.
    public decimal? PhaseReceivableAmount { get; init; }
    public bool IsAssignedToMonth { get; init; }
    public string FinanceMode { get; init; } = "LEGACY";
    public string AmountBasis { get; init; } = "NET_EXCLUDING_TAX";
    public IReadOnlyList<ProjectPhaseCashMonthResponse> MonthlyCash { get; init; } = [];
    public string CashSource { get; init; } = "UNKNOWN";
    public ProjectPhaseContractValueCheckResponse? ContractValueCheck { get; init; }
    public static ProjectPhaseResponse From(ProjectPhase p, ProjectPhaseFinanceResponse? f, DateOnly? asOfDate = null,
        bool? receiptsIncludeVat = null)
    {
        var collectibleAmount = p.UsesReceiptFinance || (receiptsIncludeVat ?? p.Project?.ReceiptsIncludeVat) == false
            ? p.AllocatedValue : p.AllocatedValue + p.TaxAmount;
        return new(p.Id, p.ProjectId,
            p.Code, p.Name, p.Sequence, p.Status, p.AllocatedValue, p.TaxAmount, f?.Revenue, f?.ActualCost,
            f?.ReceivedAmount, f?.PaidAmount, p.ActualStartDate, p.ActualEndDate, p.AcceptedDate, p.Notes)
        {
            ProjectRevision = p.Project?.Revision ?? 0,
            ActualAcceptanceDate = p.ActualAcceptanceDate,
            PaymentStatus = ComputePaymentStatus(collectibleAmount, f?.ReceivedAmount).ToString(),
            IsGeneralFinance = p.IsGeneralFinance,
            MonthlyCash = p.UsesReceiptFinance ? [] : ProjectPhaseMonthlyCash.Read(p, asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))),
            FinanceMode = p.UsesReceiptFinance ? "RECEIPT_NET" : "LEGACY",
            AmountBasis = p.UsesReceiptFinance || (receiptsIncludeVat ?? p.Project?.ReceiptsIncludeVat) == false ? "NET_EXCLUDING_TAX" : "LEGACY_CASH_INCLUDING_TAX",
            PhaseReceivableAmount = p.UsesReceiptFinance
                ? p.AllocatedValue - f?.ReceivedAmount
                : ProjectFinancials.PhaseReceivable(p, asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))),
            IsAssignedToMonth = p.ActualAcceptanceDate.HasValue,
            CashSource = p.UsesReceiptFinance ? "PHASE_RECEIPT_NET" : ProjectPhaseMonthlyCash.HasSource(p) ? "MONTHLY_CASH" :
                f?.ReceivedAmount != null || f?.PaidAmount != null ? "LEGACY_UNASSIGNED_TOTAL" : "UNKNOWN",
            CollectibleAmount = collectibleAmount
        };
    }

    private static ProjectPhasePaymentStatus ComputePaymentStatus(decimal? collectibleAmount, decimal? receivedAmount)
    {
        if (receivedAmount is null or <= 0)
            return ProjectPhasePaymentStatus.NOT_RECEIVED;

        if (collectibleAmount.HasValue && collectibleAmount.Value - receivedAmount.Value <= 0)
            return ProjectPhasePaymentStatus.COLLECTED;

        return ProjectPhasePaymentStatus.PARTIAL;
    }
}
