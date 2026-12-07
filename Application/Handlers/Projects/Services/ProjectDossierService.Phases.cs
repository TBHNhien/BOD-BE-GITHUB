using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;
using FluentValidation;
namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> SavePhaseAsync(ulong projectId, ulong? phaseId, ProjectPhaseRequest r, CancellationToken ct) =>
        ExecuteAsync(new() { ProjectId = projectId, ExpectedProjectRevision = r.ExpectedProjectRevision }, async (p, token) =>
        {
            var finance = r.FinanceUpdate();
            if (finance != null || r.Specifies(nameof(r.MonthlyCash))) await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
            await new ProjectPhaseRequestValidator(!phaseId.HasValue).ValidateAndThrowAsync(r, token);
            var phase = phaseId.HasValue ? p.Phases.SingleOrDefault(x => x.Id == phaseId)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound)
                : new ProjectPhase { ProjectId = p.Id, Status = ProjectPhaseStatus.PLANNED };
            if (r.IsGeneralFinance.HasValue && r.IsGeneralFinance != phase.IsGeneralFinance && phase.Finances.Count > 0)
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.GeneralFinanceFlagLocked);
            r.ApplyTo(phase);
            if (phase.IsGeneralFinance && p.Phases.Any(x => x.Id != phase.Id && x.IsGeneralFinance))
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.GeneralFinanceAlreadyExists);
            if (!phaseId.HasValue)
            {
                var identity = await projects.GetNextPhaseIdentityAsync(p.Id, token);
                phase.Code = identity.NextCode; phase.Sequence = r.Sequence ?? identity.NextSequence;
            }
            if (await projects.HasPhaseConflictAsync(p.Id, phaseId, phase.Code, phase.Sequence, token))
                throw new ProjectDossierException(409, MessageConstants.Project.PhaseConflict);
            await new ProjectPhaseStateValidator(Today).ValidateAndThrowAsync(phase, token);
            var monthly = r.Specifies(nameof(r.MonthlyCash)) ? r.MonthlyCash! : ProjectPhaseMonthlyCash.Read(phase, Today)
                .Select(row => new ProjectPhaseCashMonthRequest { Month = row.Month, ReceivedAmount = row.ReceivedAmount, PaidAmount = row.PaidAmount }).ToArray();
            ProjectPhaseMonthlyCash.Validate(phase, monthly, Today);
            if (!phaseId.HasValue) p.Phases.Add(phase);
            await dossier.SaveAsync(token);
            if (r.Specifies(nameof(r.MonthlyCash)))
            {
                await ApplyMonthlyCashAsync(p, phase, monthly, token);
                finance ??= new() { ExpectedProjectRevision = r.ExpectedProjectRevision };
                finance.ReceivedAmount = ProjectFinancials.SumComplete(monthly.Select(row => row.ReceivedAmount));
                finance.PaidAmount = ProjectFinancials.SumComplete(monthly.Select(row => row.PaidAmount));
            }
            if (finance != null) await ApplyFinanceAsync(p, phase, finance, token, r.Specifies(nameof(r.MonthlyCash)));
            else if (r.Specifies(nameof(r.ActualEndDate))) await rollup.RefreshAsync(p, ct: token);
            return (phase.Id, "SAVED", ProjectPhaseContractValues.Check(p, p.Revision + 1));
        }, ct);

    private async Task ApplyMonthlyCashAsync(Project p, ProjectPhase phase, IReadOnlyList<ProjectPhaseCashMonthRequest> rows, CancellationToken ct)
    {
        var previous = ProjectPhaseMonthlyCash.Latest(phase, Today).ToDictionary(row => row.ReportDate);
        var next = rows.ToDictionary(row => { ProjectPhaseCashMonthRequest.TryMonth(row.Month, out var month); return month; });
        var actor = await ActorAsync(ct);
        foreach (var month in previous.Keys.Union(next.Keys).Order())
        {
            previous.TryGetValue(month, out var old);
            next.TryGetValue(month, out var value);
            if (old != null && old.ReceivedAmountCumulative == value?.ReceivedAmount && old.PaidCostCumulative == value?.PaidAmount) continue;
            phase.Finances.Add(new()
            {
                ProjectId = p.Id, PhaseId = phase.Id, Currency = p.Currency,
                ReportDate = month, RecordedAt = Now, CreatedByUserId = actor,
                LastManualUpdatedAt = Now, LastManualUpdatedByUserId = actor,
                ProjectRevision = p.Revision + 1, ChangeSetId = operation.ChangeSetId,
                UpdateOrigin = ProjectFinanceUpdateOrigin.MONTHLY_CASH,
                ReceivedAmountCumulative = value?.ReceivedAmount, PaidCostCumulative = value?.PaidAmount,
                ChangedFields = [nameof(ProjectPhaseFinance.ReceivedAmountCumulative), nameof(ProjectPhaseFinance.PaidCostCumulative)]
            });
        }
    }
}
