using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseResponse(ulong Id, ulong ProjectId, string Code, string Name, string? Description,
    int Sequence, ProjectPhaseStatus Status, decimal? ProgressPercent, DateOnly? PlannedStartDate, DateOnly? PlannedEndDate,
    DateOnly? ActualStartDate, DateOnly? ActualEndDate, DateOnly? AcceptedDate, string? Notes,
    DateTime? CreatedAt, DateTime? UpdatedAt, ProjectPhaseFinanceResponse? LatestFinance)
{
    public long ProjectRevision { get; init; }
    public bool IsGeneralFinance { get; init; }
    public decimal? PlannedProgressPercent { get; init; }
    public decimal? AllocatedValue { get; init; }
    public decimal? CollectibleAmount { get; init; }
    public decimal? TaxAmount { get; init; }
    public DateOnly? ExpectedAcceptanceDate { get; init; }
    public DateOnly? ExpectedPaymentDate { get; init; }
    public decimal? ExpectedPaymentAmount { get; init; }
    public string? ExpectedPaymentCondition { get; init; }
    public ulong? OwnerUserId { get; init; }
    public string? BlockerSummary { get; init; }
    public string? NextAction { get; init; }
    public DateOnly? NextActionDueDate { get; init; }
    public static ProjectPhaseResponse From(ProjectPhase p, ProjectPhaseFinanceResponse? finance) => new(p.Id, p.ProjectId,
        p.Code, p.Name, p.Description, p.Sequence, p.Status, p.ProgressPercent, p.PlannedStartDate, p.PlannedEndDate,
        p.ActualStartDate, p.ActualEndDate, p.AcceptedDate, p.Notes, p.CreatedAt, p.LastModifiedAt, finance)
    {
        ProjectRevision = p.Project?.Revision ?? 0,
        IsGeneralFinance = p.IsGeneralFinance,
        PlannedProgressPercent = p.PlannedProgressPercent,
        AllocatedValue = p.AllocatedValue,
        TaxAmount = p.TaxAmount,
        CollectibleAmount = p.Project?.ReceiptsIncludeVat == false ? p.AllocatedValue : p.AllocatedValue + p.TaxAmount,
        ExpectedAcceptanceDate = p.ExpectedAcceptanceDate,
        ExpectedPaymentDate = p.ExpectedPaymentDate,
        ExpectedPaymentAmount = p.ExpectedPaymentAmount,
        ExpectedPaymentCondition = p.ExpectedPaymentCondition,
        OwnerUserId = p.OwnerUserId,
        BlockerSummary = p.BlockerSummary,
        NextAction = p.NextAction,
        NextActionDueDate = p.NextActionDueDate
    };
}
