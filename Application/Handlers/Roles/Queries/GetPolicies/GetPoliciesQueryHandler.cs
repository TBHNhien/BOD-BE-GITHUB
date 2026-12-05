using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetPolicies;

public class GetPoliciesQueryHandler(
    IPolicyRepository policyRepository
) : IRequestHandler<GetPoliciesQuery, AppResponse<List<GetPoliciesResponse>>>
{
    public async Task<AppResponse<List<GetPoliciesResponse>>> Handle(GetPoliciesQuery request, CancellationToken cancellationToken)
    {
        var policies = await policyRepository.GetAllAsync<GetPoliciesResponse>(
            cancellationToken: cancellationToken
        );

        var definitions = Permissions.GetAll().ToDictionary(x => x.Code);
        foreach (var policy in policies)
        {
            definitions.TryGetValue(policy.Code, out var definition);
            policy.NameEn = definition?.NameEn ?? policy.Name;
            policy.ModuleName = definition?.ModuleName ?? policy.Module ?? policy.Code;
            policy.ModuleNameEn = definition?.ModuleNameEn ?? policy.Module ?? policy.Code;
            policy.ModuleOrder = definition?.ModuleOrder ?? int.MaxValue;
        }

        policies = policies.OrderBy(x => x.ModuleOrder)
            .ThenBy(x => x.Module, StringComparer.Ordinal)
            .ThenBy(x => x.Code, StringComparer.Ordinal)
            .ToList();

        return AppResponse<List<GetPoliciesResponse>>.Success(policies);
    }
}
