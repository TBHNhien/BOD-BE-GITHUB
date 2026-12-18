using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.CreateResourceRole;

public class CreateResourceRoleCommandHandler(
    IResourceRoleRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateResourceRoleCommand, AppResponse<ResourceRoleResponse>>
{
    public Task<AppResponse<ResourceRoleResponse>> Handle(
        CreateResourceRoleCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteWithCodeRetryAsync<ResourceRole, AppResponse<ResourceRoleResponse>>(async ct =>
        {
            string? code;
            if (!string.IsNullOrWhiteSpace(request.Code))
            {
                if (await repository.CodeExistsAsync(request.Code, cancellationToken: ct))
                    return AppResponse<ResourceRoleResponse>.Fail(
                        MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);
                code = request.Code;
            }
            else
            {
                code = await EntityCodeGenerator.GenerateAsync(
                    request.Name,
                    "ROLE",
                    (candidate, token) => repository.CodeExistsAsync(candidate, cancellationToken: token),
                    ct);
                if (code == null)
                    return AppResponse<ResourceRoleResponse>.Fail(
                        MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);
            }

            var role = new ResourceRole { Code = code };
            request.ApplyTo(role);
            repository.Add(role);
            await repository.SaveChangesAsync(ct);

            return AppResponse<ResourceRoleResponse>.Success(
                ResourceRoleResponse.From(role, 0),
                statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
}
