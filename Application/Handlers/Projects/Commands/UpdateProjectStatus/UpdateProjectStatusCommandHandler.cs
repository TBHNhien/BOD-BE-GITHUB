using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommandHandler(IProjectRepository projectRepository, IUnitOfWork unitOfWork,
    ProjectFinanceRollup rollup, IDateTimeService clock, ICurrentUserService currentUser, IPolicyRepository policies)
    : IRequestHandler<UpdateProjectStatusCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProjectStatusCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            if (request.Status == project.Status)
                return AppResponse.Success();

            if (project.Status is nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED))
            {
                if (!currentUser.IsSuperAdministrator && (currentUser.UserId is not { } actor ||
                    !(await policies.GetAllPoliciesByUserId(actor)).Contains(Permissions.Project.DocumentCorrect)))
                    throw new Domain.Exceptions.ProjectDossierException(403, MessageConstants.ProjectDossier.ClosedProjectCorrectionPermission);
                if (string.IsNullOrWhiteSpace(request.Reason))
                    throw new Domain.Exceptions.ProjectDossierException(400, MessageConstants.ProjectDossier.ClosedProjectReasonRequired);
                project.LastChangeReason = request.Reason.Trim();
                project.ActualEndDate = null;
            }

            if (request.Status == nameof(ProjectStatus.IN_PROGRESS))
            {
                var contract = await projectRepository.GetContractAsync(project.Id, ct);
                var today = DateOnly.FromDateTime(clock.SeaNow);
                if (project.CustomerPartnerId is not { } customerId ||
                    !await projectRepository.LockCustomerAsync(customerId, ct) ||
                    (contract == null || !Domain.Entities.Business.ProjectContractTerms.Resolve(contract, contract.Addenda, today).IsContractValid(contract)) ||
                    !await projectRepository.AnyAsync(p => p.Id == project.Id &&
                        p.Phases.Any(phase => phase.Status != ProjectPhaseStatus.CANCELLED), ct))
                    return AppResponse.Fail(MessageConstants.Project.ProjectActivationRequirements,
                        statusCode: HttpStatusCode.Conflict);
            }

            if (request.Status == nameof(ProjectStatus.ACCEPTED))
            {
                await rollup.ValidateAcceptanceAsync(project.Id, ct);
                project.ProgressPercent = 100;
            }

            project.Status = request.Status;
            project.Revision++;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
