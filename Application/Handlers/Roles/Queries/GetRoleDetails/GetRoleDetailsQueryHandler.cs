using Domain.Entities.System;

namespace Application.Handlers.Roles.Queries.GetRoleDetails;

using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;
using System.Net;

public class GetRoleDetailsQueryHandler(
    IRoleRepository roleRepository,
    IRolePolicyRepository rolePolicyRepository
) : IRequestHandler<GetRoleDetailsQuery, AppResponse<GetRoleDetailsResponse>>
{
    public async Task<AppResponse<GetRoleDetailsResponse>> Handle(
        GetRoleDetailsQuery request,
        CancellationToken cancellationToken
    )
    {
        var dbRole = await roleRepository.FirstOrDefaultAsync(
            predicate: x => x.Code != nameof(AppRoleEnum.SuperAdministrator).ToUpper()
                         && x.Id == request.Id,
            cancellationToken: cancellationToken
        );

        if (dbRole == null)
            return AppResponse<GetRoleDetailsResponse>.Fail(message: MessageConstants.Role.NotFound, statusCode: HttpStatusCode.NotFound);

        var rolePolicies = await rolePolicyRepository.GetAllAsync(
            predicate: p => p.RoleId == request.Id,
            includes: [nameof(RolePolicy.Policy)],
            asNoTracking: true,
            cancellationToken: cancellationToken
        );

        var response = new GetRoleDetailsResponse
        {
            Id = dbRole.Id,

            Name = dbRole.Name!,
            NameEn = dbRole.NameEn!,
            Code = dbRole.Code!,
            IsActive = dbRole.IsActive,
            Description = dbRole.Description,
            CreatedAt = dbRole.CreatedAt,

            RolePolicies = rolePolicies
                .Where(x => x.Policy != null)
                .Select(x => new PolicyDTO
                {
                    Name = x.Policy!.Name,
                    Code = x.Policy.Code
                })
                .ToList()
        };

        return AppResponse<GetRoleDetailsResponse>.Success(response);
    }
}