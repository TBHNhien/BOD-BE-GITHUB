using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectPhase;

public class UpdateProjectPhaseCommandHandler(
    IProjectRepository projects, IUnitOfWork unitOfWork, ProjectFinanceRollup rollup, IDateTimeService clock,
    IProjectDossierRepository dossier, ICurrentUserService currentUser)
    : IRequestHandler<UpdateProjectPhaseCommand, AppResponse<ProjectPhaseResponse>>
{
    public Task<AppResponse<ProjectPhaseResponse>> Handle(UpdateProjectPhaseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            var phase = await projects.GetPhaseAsync(project.Id, request.PhaseId, ct, tracked: true);
            if (phase == null)
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound);
            if (project.Status == nameof(ProjectStatus.ACCEPTED) &&
                (phase.Status is not (ProjectPhaseStatus.ACCEPTED or ProjectPhaseStatus.CANCELLED) ||
                 request.Status != null && request.Status != phase.Status.ToString()))
                return AppResponse<ProjectPhaseResponse>.Fail(
                    MessageConstants.Project.AcceptedProjectPhaseLocked, statusCode: HttpStatusCode.Conflict);

            if ((request.Code != null && request.Code != phase.Code || request.Sequence.HasValue && request.Sequence != phase.Sequence) &&
                await projects.HasPhaseConflictAsync(project.Id, phase.Id, request.Code ?? phase.Code, request.Sequence ?? phase.Sequence, ct))
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.PhaseConflict, statusCode: HttpStatusCode.Conflict);

            var previousStatus = phase.Status;
            if (request.Status == nameof(ProjectPhaseStatus.ACCEPTED) && previousStatus != ProjectPhaseStatus.ACCEPTED)
                throw new Domain.Exceptions.ProjectDossierException(409, MessageConstants.ProjectDossier.UsePhaseAcceptanceAction);
            if (previousStatus == ProjectPhaseStatus.ACCEPTED && request.Specifies(nameof(request.AcceptedDate)) && request.AcceptedDate != phase.AcceptedDate)
                throw new Domain.Exceptions.ProjectDossierException(409, MessageConstants.ProjectDossier.PhaseAcceptanceDateReadOnly);
            var previousProgress = phase.ProgressPercent;
            request.ApplyTo(phase);
            if (phase.OwnerUserId.HasValue && !await dossier.UserExistsAsync(phase.OwnerUserId.Value, ct))
                throw new Domain.Exceptions.ProjectDossierException(400, MessageConstants.ProjectDossier.PhaseOwnerNotFound);
            if (request.Specifies(nameof(request.OwnerUserId)) || request.Specifies(nameof(request.BlockerSummary)) ||
                request.Specifies(nameof(request.NextAction)) || request.Specifies(nameof(request.NextActionDueDate)))
            { phase.SituationUpdatedAt = clock.UtcNow; phase.SituationUpdatedByUserId = currentUser.UserId; }
            if (!ProjectPhaseStateValidator.CanTransition(previousStatus, phase.Status))
                throw new ValidationException([new ValidationFailure(nameof(request.Status), MessageConstants.Project.PhaseStatusTransition)]);
            if (phase.Status is ProjectPhaseStatus.ON_HOLD or ProjectPhaseStatus.CANCELLED &&
                phase.ProgressPercent != previousProgress)
                throw new ValidationException([new ValidationFailure(nameof(request.ProgressPercent), MessageConstants.Project.PhaseProgressLocked)]);

            await new ProjectPhaseStateValidator(DateOnly.FromDateTime(clock.SeaNow)).ValidateAndThrowAsync(phase, ct);
            var contract = await projects.GetContractAsync(project.Id, ct);
            if (phase.Status == ProjectPhaseStatus.CANCELLED && previousStatus != phase.Status)
                await rollup.RefreshAsync(project, contract, ct);

            await projects.SaveChangesAsync(ct);
            var latest = await projects.GetLatestPhaseFinanceAsync(phase.Id, ct);
            project.Revision++;
            return AppResponse<ProjectPhaseResponse>.Success(ProjectPhaseResponse.From(phase,
                latest == null ? null : ProjectPhaseFinanceResponse.From(latest, contract?.Currency)));
        }, cancellationToken: cancellationToken);
}
