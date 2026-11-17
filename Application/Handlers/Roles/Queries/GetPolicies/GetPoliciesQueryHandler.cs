using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetPolicies;

public class GetPoliciesQueryHandler(
    IPolicyRepository policyRepository
) : IRequestHandler<GetPoliciesQuery, AppResponse<List<GetPoliciesResponse>>>
{
    public async Task<AppResponse<List<GetPoliciesResponse>>> Handle(GetPoliciesQuery request, CancellationToken cancellationToken)
    {
        var policies = await policyRepository.GetAllAsync<GetPoliciesResponse>(
            orderBy: p => p.OrderBy(x => x.Name)
        );

        return AppResponse<List<GetPoliciesResponse>>.Success(policies);
    }
}
