using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommandHandler(IProjectRepository projectRepository, IUnitOfWork unitOfWork,
    ProjectFinanceRollup rollup, IDateTimeService clock)
    : IRequestHandler<UpdateProjectStatusCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProjectStatusCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projectRepository.GetForUpdateAsync(request.Id, false, false, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

            if (request.Status == project.Status)
                return AppResponse.Success();

            if (request.Status == nameof(ProjectStatus.IN_PROGRESS))
            {
                var contract = await projectRepository.GetContractAsync(project.Id, ct);
                var today = DateOnly.FromDateTime(clock.SeaNow);
                if (project.CustomerPartnerId is not { } customerId ||
                    !await projectRepository.LockCustomerAsync(customerId, ct) ||
                    contract?.Status is not (ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE) ||
                    contract.SignedDate is not { } signedDate || signedDate > today ||
                    (contract.Status == ProjectContractStatus.EFFECTIVE &&
                     (contract.EffectiveDate is not { } effectiveDate || effectiveDate > today)) ||
                    contract.ExpiryDate < today ||
                    !await projectRepository.AnyAsync(p => p.Id == project.Id &&
                        p.Phases.Any(phase => phase.Status != ProjectPhaseStatus.CANCELLED), ct))
                    return AppResponse.Fail(MessageConstants.Project.ProjectActivationRequirements,
                        statusCode: HttpStatusCode.Conflict);
            }

            if (request.Status == nameof(ProjectStatus.ACCEPTED))
                await rollup.ValidateAcceptanceAsync(project.Id, ct);

            project.Status = request.Status;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
    }
}
