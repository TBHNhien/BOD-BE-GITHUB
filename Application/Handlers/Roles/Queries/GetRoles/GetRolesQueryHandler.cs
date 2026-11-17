using Application.Common.Helpers;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetRoles;

public class GetRolesQueryHandler(
    IRoleRepository roleRepository
) : IRequestHandler<GetRolesQuery, AppResponse<IPaginate<GetRolesResponse>>>
{
    public async Task<AppResponse<IPaginate<GetRolesResponse>>> Handle(
        GetRolesQuery request, CancellationToken cancellationToken
    )
    {
        var pageSize = request.PageSize switch
        {
            10 or 20 or 50 or 100 => request.PageSize,
            _ => 10
        };

        var searchPredicate = SearchNormalizer.BuildTextSearchPredicate<ApplicationRole>(
            request.Search,
            x => x.Name,
            x => x.NameEn,
            x => x.Code);

        var roles = await roleRepository.GetPagingListAsync<GetRolesResponse>(
            predicate: searchPredicate.AndAlso(x =>
                x.Code != nameof(AppRoleEnum.SuperAdministrator)
                && (!request.IsActive.HasValue || x.IsActive == request.IsActive.Value)),

            orderBy: x => x.OrderBy(x => x.Id).ThenBy(x => x.Code),

            page: request.Page,
            size: pageSize,

            cancellationToken: cancellationToken
        );

        return AppResponse<IPaginate<GetRolesResponse>>.Success(roles);
    }
}
