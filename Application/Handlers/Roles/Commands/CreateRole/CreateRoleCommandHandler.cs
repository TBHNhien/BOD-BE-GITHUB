using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;

namespace Application.Handlers.Roles.Commands.CreateRole;

public class CreateRoleCommandHandler(
    IUnitOfWork uow,
    IRoleRepository roleRepository,
    IRolePolicyRepository rolePolicyRepository,
    IPolicyRepository policyRepository
) : IRequestHandler<CreateRoleCommand, AppResponse>
{
    public Task<AppResponse> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        return uow.ExecuteInTransactionAsync(
            async ct =>
            {
                await roleRepository.AcquireCodeAllocationLockAsync(ct);

                var existingCodes = await roleRepository.GetAllAsync(
                    role => role.Code!, predicate: role => role.Code != null, cancellationToken: ct);
                var reservedCodes = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
                reservedCodes.UnionWith(Enum.GetNames<AppRoleEnum>());

                var code = await EntityCodeGenerator.GenerateAsync(
                    request.Name, "ROLE", (candidate, _) => Task.FromResult(reservedCodes.Contains(candidate)), ct);
                if (code == null)
                    return AppResponse.Fail(MessageConstants.Role.AlreadyExists, statusCode: HttpStatusCode.Conflict);

                var dbRole = request.Adapt<ApplicationRole>();
                dbRole.Code = code;
                dbRole.IsActive = true;
                roleRepository.Add(dbRole);

                if (request.SelectedPolicyIds?.Count > 0)
                {
                    var allPolicies = await policyRepository.GetAllAsync(cancellationToken: ct);
                    var allPolicyIds = allPolicies.Select(x => x.Id).ToList();

                    var newPermissions = request.SelectedPolicyIds
                        .Where(selectedPolicyId => allPolicyIds.Contains(selectedPolicyId))
                        .Select(policyId => new RolePolicy
                        {
                            Role = dbRole,
                            Policy = allPolicies.First(x => x.Id == policyId)
                        });

                    rolePolicyRepository.AddRange(newPermissions);
                }

                var result = await roleRepository.SaveChangesAsync(ct);
                return result >= 0 ? AppResponse.Success() : AppResponse.Fail();
            },
            cancellationToken: cancellationToken
        );
    }
}
