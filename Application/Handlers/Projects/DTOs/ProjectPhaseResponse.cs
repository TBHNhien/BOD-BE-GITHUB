using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public record ProjectPhaseResponse(
    ulong Id,
    ulong ProjectId,
    string Code,
    string Name,
    string? Description,
    int Sequence,
    ProjectPhaseStatus Status,
    decimal ProgressPercent,
    DateOnly? PlannedStartDate,
    DateOnly? PlannedEndDate,
    DateOnly? ActualStartDate,
    DateOnly? ActualEndDate,
    DateOnly? AcceptedDate,
    string? Notes,
    DateTime? CreatedAt,
    DateTime? UpdatedAt,
    ProjectPhaseFinanceResponse? LatestFinance)
{
    public ulong? OwnerUserId { get; init; }
    public string? BlockerSummary { get; init; }
    public string? NextAction { get; init; }
    public DateOnly? NextActionDueDate { get; init; }
    public DateTime? SituationUpdatedAt { get; init; }
    public ulong? SituationUpdatedByUserId { get; init; }
    public ulong? FinalAcceptanceId { get; init; }
    public static ProjectPhaseResponse From(ProjectPhase phase, ProjectPhaseFinanceResponse? latestFinance) => new(
        phase.Id, phase.ProjectId, phase.Code, phase.Name, phase.Description, phase.Sequence, phase.Status,
        phase.ProgressPercent, phase.PlannedStartDate, phase.PlannedEndDate, phase.ActualStartDate, phase.ActualEndDate,
        phase.AcceptedDate, phase.Notes, phase.CreatedAt, phase.LastModifiedAt, latestFinance)
        { OwnerUserId = phase.OwnerUserId, BlockerSummary = phase.BlockerSummary, NextAction = phase.NextAction,
            NextActionDueDate = phase.NextActionDueDate, SituationUpdatedAt = phase.SituationUpdatedAt,
            SituationUpdatedByUserId = phase.SituationUpdatedByUserId, FinalAcceptanceId = phase.FinalAcceptanceId };
}
