using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Handlers.ResourceRoles.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.UpdateResourceRole;

public class UpdateResourceRoleCommandHandler(
    IResourceRoleRepository repository,
    ProjectDossierService dossierService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateResourceRoleCommand, AppResponse<ResourceRoleResponse>>
{
    public Task<AppResponse<ResourceRoleResponse>> Handle(
        UpdateResourceRoleCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var role = await repository.GetForUpdateAsync(request.Id, ct);
            if (role == null)
                return AppResponse<ResourceRoleResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            if (!string.IsNullOrWhiteSpace(request.Code) &&
                !string.Equals(request.Code, role.Code, StringComparison.Ordinal))
            {
                if (await repository.CodeExistsAsync(request.Code, role.Id, ct))
                    return AppResponse<ResourceRoleResponse>.Fail(
                        MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);
                role.Code = request.Code;
            }

            var costChanged = role.DefaultUnitCost != request.DefaultUnitCost;
            request.ApplyTo(role);
            await repository.SaveChangesAsync(ct);

            if (costChanged)
                await dossierService.SyncProjectsForRoleDefaultCostChangeAsync(role.Id, ct);

            var counts = await repository.GetActiveProjectCountsAsync(ct);
            return AppResponse<ResourceRoleResponse>.Success(
                ResourceRoleResponse.From(role, counts.GetValueOrDefault(role.Id)));
        }, cancellationToken: cancellationToken);
}
