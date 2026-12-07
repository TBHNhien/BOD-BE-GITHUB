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
            if (finance != null) await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
            await new ProjectPhaseRequestValidator(!phaseId.HasValue).ValidateAndThrowAsync(r, token);
            var phase = phaseId.HasValue ? p.Phases.SingleOrDefault(x => x.Id == phaseId)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound)
                : new ProjectPhase { ProjectId = p.Id, Status = ProjectPhaseStatus.NOT_ACCEPTED, UsesReceiptFinance = true };
            if (r.IsGeneralFinance.HasValue && r.IsGeneralFinance != phase.IsGeneralFinance && phase.Finances.Count > 0)
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.GeneralFinanceFlagLocked);
            if (phase.UsesReceiptFinance && r.Specifies(nameof(r.AcceptedDate)))
                await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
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
            if (!phaseId.HasValue) p.Phases.Add(phase);
            await dossier.SaveAsync(token);
            if (finance != null) await ApplyFinanceAsync(p, phase, finance, token);
            else if (phase.UsesReceiptFinance && r.Specifies(nameof(r.AcceptedDate)))
                await AppendReceiptAsync(p, phase, ProjectFinancials.Phase(phase, Today)?.ReceivedAmountCumulative, phase.Notes, token);
            else if (r.Specifies(nameof(r.ActualEndDate))) await rollup.RefreshAsync(p, ct: token);
            return (phase.Id, "SAVED", ProjectPhaseContractValues.Check(p, p.Revision + 1));
        }, ct);

}
