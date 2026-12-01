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
    IProjectRepository projects, IUnitOfWork unitOfWork, ProjectFinanceRollup rollup, IDateTimeService clock)
    : IRequestHandler<UpdateProjectPhaseCommand, AppResponse<ProjectPhaseResponse>>
{
    public Task<AppResponse<ProjectPhaseResponse>> Handle(UpdateProjectPhaseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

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
            var previousProgress = phase.ProgressPercent;
            request.ApplyTo(phase);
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
            return AppResponse<ProjectPhaseResponse>.Success(ProjectPhaseResponse.From(phase,
                latest == null ? null : ProjectPhaseFinanceResponse.From(latest, contract?.Currency)));
        }, cancellationToken: cancellationToken);
}
