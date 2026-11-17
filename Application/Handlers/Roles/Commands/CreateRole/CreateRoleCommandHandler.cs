using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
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
    public async Task<AppResponse> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var dbRole = await roleRepository.FirstOrDefaultAsync(
            predicate: x => x.Code == request.Code,
            cancellationToken: cancellationToken
        );

        if (dbRole != null) return AppResponse.Fail(MessageConstants.Role.AlreadyExists);

        dbRole = request.Adapt<ApplicationRole>();
        dbRole.IsActive = true;

        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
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

                return await roleRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        return result >= 0 ? AppResponse.Success() : AppResponse.Fail();
    }
}
