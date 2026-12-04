using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectPhase;

public class CreateProjectPhaseCommandHandler(
    IProjectRepository projects, IUnitOfWork unitOfWork, ProjectFinanceRollup rollup, IDateTimeService clock,
    IProjectDossierRepository dossier)
    : IRequestHandler<CreateProjectPhaseCommand, AppResponse<ProjectPhaseResponse>>
{
    public Task<AppResponse<ProjectPhaseResponse>> Handle(CreateProjectPhaseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);
            if (project.Status is nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED))
                return AppResponse<ProjectPhaseResponse>.Fail(
                    MessageConstants.Project.AcceptedProjectPhaseLocked, statusCode: HttpStatusCode.Conflict);

            var (nextCode, nextSequence) = await projects.GetNextPhaseIdentityAsync(project.Id, ct);
            var phase = new ProjectPhase { ProjectId = project.Id };
            request.ApplyTo(phase);
            phase.Code = nextCode;
            if (!request.Sequence.HasValue)
                phase.Sequence = nextSequence;
            if (phase.OwnerUserId.HasValue && !await dossier.UserExistsAsync(phase.OwnerUserId.Value, ct))
                throw new Domain.Exceptions.ProjectDossierException(400, MessageConstants.ProjectDossier.PhaseOwnerNotFound);
            if (phase.Status != ProjectPhaseStatus.PLANNED)
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.PhaseInitialStatus);
            await new ProjectPhaseStateValidator(DateOnly.FromDateTime(clock.SeaNow)).ValidateAndThrowAsync(phase, ct);
            if (await projects.HasPhaseConflictAsync(project.Id, null, phase.Code, phase.Sequence, ct))
                return AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.PhaseConflict, statusCode: HttpStatusCode.Conflict);

            projects.AddPhase(phase);
            var contract = await projects.GetContractAsync(project.Id, ct);
            await rollup.RefreshAsync(project, contract, ct);
            await projects.SaveChangesAsync(ct);
            project.Revision++;
            return AppResponse<ProjectPhaseResponse>.Success(ProjectPhaseResponse.From(phase, null), statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
}
