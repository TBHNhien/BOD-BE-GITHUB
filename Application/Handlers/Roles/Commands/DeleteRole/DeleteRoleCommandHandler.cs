using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;
using System.Net;

namespace Application.Handlers.Roles.Commands.DeleteRole;

public class DeleteRoleCommandHandler(
    IUnitOfWork uow,
    IRoleRepository roleRepository,
    IRolePolicyRepository rolePolicyRepository
) : IRequestHandler<DeleteRoleCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteRoleCommand request, CancellationToken cancellationToken) =>
        uow.ExecuteInTransactionAsync(async ct =>
        {
            var dbRole = await roleRepository.GetForDeleteAsync(request.Id, ct);

            if (dbRole == null || string.Equals(
                dbRole.Code, nameof(AppRoleEnum.SuperAdministrator), StringComparison.OrdinalIgnoreCase))
            {
                return AppResponse.Fail(
                    message: MessageConstants.Role.NotFound,
                    statusCode: HttpStatusCode.NotFound);
            }

            var hasAssignedUsers = await roleRepository.AnyUserRolesAsync(
                predicate: userRole => userRole.RoleId == dbRole.Id && userRole.User.DeletedAt == null,
                cancellationToken: ct);

            if (hasAssignedUsers)
                return AppResponse.Fail(message: MessageConstants.Role.CannotDeleteWhenHasUsers);

            rolePolicyRepository.RemoveRange(dbRole.RolePolicies);
            roleRepository.Remove(dbRole);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}

