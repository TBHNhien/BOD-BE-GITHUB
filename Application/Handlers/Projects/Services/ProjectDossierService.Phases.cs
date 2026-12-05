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
            if (r.Finance != null) await RequirePermissionAsync(Permissions.Project.FinanceUpdate);
            await new ProjectPhaseRequestValidator(!phaseId.HasValue).ValidateAndThrowAsync(r, token);
            var phase = phaseId.HasValue ? p.Phases.SingleOrDefault(x => x.Id == phaseId)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound) : new ProjectPhase { ProjectId = p.Id, Status = ProjectPhaseStatus.PLANNED };
            if (r.IsGeneralFinance.HasValue && r.IsGeneralFinance != phase.IsGeneralFinance && phase.Finances.Count > 0)
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.GeneralFinanceFlagLocked);
            r.ApplyTo(phase);
            if (phase.IsGeneralFinance && p.Phases.Any(x => x.Id != phase.Id && x.IsGeneralFinance))
                throw new ProjectDossierException(409, MessageConstants.ProjectDossier.GeneralFinanceAlreadyExists);
            if (r.OwnerUserId.HasValue && !await dossier.UserExistsAsync(r.OwnerUserId.Value, token)) throw new ProjectDossierException(400, MessageConstants.User.NotFound);
            if (!phaseId.HasValue)
            {
                var identity = await projects.GetNextPhaseIdentityAsync(p.Id, token);
                phase.Code = identity.NextCode; phase.Sequence = r.Sequence ?? identity.NextSequence;
            }
            if (await projects.HasPhaseConflictAsync(p.Id, phaseId, phase.Code, phase.Sequence, token)) throw new ProjectDossierException(409, MessageConstants.Project.PhaseConflict);
            await new ProjectPhaseStateValidator(Today).ValidateAndThrowAsync(phase, token);
            if (!phaseId.HasValue) p.Phases.Add(phase);
            await dossier.SaveAsync(token);
            if (r.Specifies(nameof(r.ProgressPercent)) || r.Specifies(nameof(r.PlannedProgressPercent)))
            {
                if (phase.IsGeneralFinance) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.GeneralFinanceNoProgress);
                CheckReportDate(r.ReportDate);
                phase.ProgressReports.Add(new()
                {
                    ProjectId = p.Id,
                    PhaseId = phase.Id,
                    ReportDate = r.ReportDate!.Value,
                    RecordedAt = Now,
                    CreatedByUserId = await ActorAsync(token),
                    ProgressPercent = r.ProgressPercent,
                    PlannedProgressPercent = r.PlannedProgressPercent,
                    ChangedFields = new[] { r.Specifies(nameof(r.ProgressPercent)) ? nameof(r.ProgressPercent) : null,
                        r.Specifies(nameof(r.PlannedProgressPercent)) ? nameof(r.PlannedProgressPercent) : null }.OfType<string>().ToArray()
                });
                await dossier.SaveAsync(token);
                var rows = phase.ProgressReports.Where(x => x.ReportDate <= Today).OrderByDescending(x => x.ReportDate).ThenByDescending(x => x.RecordedAt).ThenByDescending(x => x.Id).ToList();
                phase.ProgressPercent = rows.FirstOrDefault(x => x.ChangedFields.Contains(nameof(r.ProgressPercent)))?.ProgressPercent;
                phase.PlannedProgressPercent = rows.FirstOrDefault(x => x.ChangedFields.Contains(nameof(r.PlannedProgressPercent)))?.PlannedProgressPercent;
            }
            if (r.Finance != null) await ApplyFinanceAsync(p, phase, r.Finance, token);
            return (phase.Id, "SAVED", null);
        }, ct);
}
