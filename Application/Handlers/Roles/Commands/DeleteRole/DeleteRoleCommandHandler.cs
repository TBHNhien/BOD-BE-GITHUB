using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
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
    public async Task<AppResponse> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var dbRole = await roleRepository.FirstOrDefaultAsync(
           predicate: x => x.Code != nameof(AppRoleEnum.SuperAdministrator).ToUpper()
                        && x.Id == request.Id,
           includes: [nameof(ApplicationRole.RolePolicies), nameof(ApplicationRole.UserRoles)],
           cancellationToken: cancellationToken
       );

        if (dbRole == null) return AppResponse.Fail(message: MessageConstants.Role.NotFound, statusCode: HttpStatusCode.NotFound);

        if (dbRole.UserRoles.Count > 0)
            return AppResponse.Fail(message: MessageConstants.Role.CannotDeleteWhenHasUsers);

        var result = await uow.ExecuteInTransactionAsync(
           async ct =>
           {
               rolePolicyRepository.RemoveRange(dbRole.RolePolicies);
               roleRepository.Remove(dbRole);
               return await roleRepository.SaveChangesAsync(ct);
           },
           cancellationToken: cancellationToken
       );

        return result >= 0 ? AppResponse.Success() : AppResponse.Fail();
    }
}

