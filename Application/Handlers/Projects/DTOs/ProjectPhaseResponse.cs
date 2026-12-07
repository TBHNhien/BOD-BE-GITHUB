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
    public bool IsGeneralFinance { get; init; }
    public decimal? CollectibleAmount { get; init; }
    public decimal? Profit => Revenue - ActualCost;
    // Phase-only management metric; independent of the manually reported Project AR.
    public decimal? PhaseReceivableAmount => ContractValue - Revenue;
    public bool IsAssignedToMonth => ActualEndDate.HasValue;
    public IReadOnlyList<ProjectPhaseCashMonthResponse> MonthlyCash { get; init; } = [];
    public string CashSource { get; init; } = "UNKNOWN";
    public ProjectPhaseContractValueCheckResponse? ContractValueCheck { get; init; }
    public static ProjectPhaseResponse From(ProjectPhase p, ProjectPhaseFinanceResponse? f, DateOnly? asOfDate = null) => new(p.Id, p.ProjectId,
        p.Code, p.Name, p.Sequence, p.Status, p.AllocatedValue, p.TaxAmount, f?.Revenue, f?.ActualCost,
        f?.ReceivedAmount, f?.PaidAmount, p.ActualStartDate, p.ActualEndDate, p.AcceptedDate, p.Notes)
    {
        ProjectRevision = p.Project?.Revision ?? 0,
        IsGeneralFinance = p.IsGeneralFinance,
        MonthlyCash = ProjectPhaseMonthlyCash.Read(p, asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))),
        CashSource = ProjectPhaseMonthlyCash.HasSource(p) ? "MONTHLY_CASH" :
            f?.ReceivedAmount != null || f?.PaidAmount != null ? "LEGACY_UNASSIGNED_TOTAL" : "UNKNOWN",
        CollectibleAmount = p.Project?.ReceiptsIncludeVat == false ? p.AllocatedValue : p.AllocatedValue + p.TaxAmount
    };
}
