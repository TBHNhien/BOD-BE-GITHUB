using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;
using System.Net;

namespace Application.Handlers.Roles.Commands.UpdateRole;

public class UpdateRoleCommandHandler(
    IUnitOfWork uow,
    IRoleRepository roleRepository,
    IRolePolicyRepository rolePolicyRepository,
    IPolicyRepository policyRepository,
    IUserPolicyCache userPolicyCache
) : IRequestHandler<UpdateRoleCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var dbRole = await roleRepository.FirstOrDefaultAsync(
            predicate: x => request.Id == x.Id,
            includes: [
                nameof(ApplicationRole.RolePolicies),
                nameof(ApplicationRole.UserRoles)
            ],
            cancellationToken: cancellationToken
        );

        if (dbRole == null)
            return AppResponse.Fail(message: MessageConstants.Role.NotFound, statusCode: HttpStatusCode.NotFound);

        if (string.Equals(dbRole.Code, nameof(AppRoleEnum.SuperAdministrator), StringComparison.OrdinalIgnoreCase))
        {
            return AppResponse.Fail(
                message: MessageConstants.Role.CannotUpdateSuperAdministrator,
                statusCode: HttpStatusCode.Forbidden);
        }

        if (request.IsActive == false && dbRole.UserRoles.Count > 0)
            return AppResponse.Fail(message: MessageConstants.Role.CannotDeactivateWhenHasUsers);

        dbRole = request.Adapt(dbRole);

        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                var newIds = request.SelectedPolicyIds?.ToHashSet();
                var currentIds = dbRole.RolePolicies.Select(x => x.PolicyId).ToHashSet();

                if (newIds is not null && !currentIds.SetEquals(newIds))
                {
                    List<Policy> policies = newIds.Count == 0
                        ? []
                        : await policyRepository.GetAllAsync(
                            predicate: x => newIds.Contains(x.Id),
                            cancellationToken: ct);

                    var newPermissions = policies.Select(policy => new RolePolicy
                    {
                        Role = dbRole,
                        Policy = policy
                    });

                    rolePolicyRepository.RemoveRange(dbRole.RolePolicies);
                    rolePolicyRepository.AddRange(newPermissions);
                }

                return await roleRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        await userPolicyCache.ClearAsync(dbRole.UserRoles.Select(x => x.UserId));

        return result >= 0 ? AppResponse.Success() : AppResponse.Fail();
    }
}
