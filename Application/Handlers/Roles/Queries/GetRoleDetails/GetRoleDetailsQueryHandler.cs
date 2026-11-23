using Domain.Entities.System;

namespace Application.Handlers.Roles.Queries.GetRoleDetails;

using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;
using System.Net;

public class GetRoleDetailsQueryHandler(
    IRoleRepository roleRepository,
    IRolePolicyRepository rolePolicyRepository,
    ICurrentUserService currentUserService
) : IRequestHandler<GetRoleDetailsQuery, AppResponse<GetRoleDetailsResponse>>
{
    public async Task<AppResponse<GetRoleDetailsResponse>> Handle(
        GetRoleDetailsQuery request,
        CancellationToken cancellationToken
    )
    {
        var superAdministratorCode = nameof(AppRoleEnum.SuperAdministrator).ToUpperInvariant();
        var hasRequestedRole = currentUserService.RoleIds.Contains(request.Id);
        var dbRole = await roleRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id
                         && (x.Code != superAdministratorCode || hasRequestedRole),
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
                    Code = x.Policy.Code,
                    Description = x.Policy.Description
                })
                .ToList()
        };

        return AppResponse<GetRoleDetailsResponse>.Success(response);
    }
}
