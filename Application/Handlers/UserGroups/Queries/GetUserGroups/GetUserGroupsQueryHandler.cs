using Application.Common.Helpers;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.UserGroups.Queries.GetUserGroups
{
    public class GetUserGroupsQueryHandler(
    IUserGroupRepository userGroupRepository
) : IRequestHandler<GetUserGroupsQuery, AppResponse<IPaginate<GetUserGroupsResponse>>>
    {
        public async Task<AppResponse<IPaginate<GetUserGroupsResponse>>> Handle(
            GetUserGroupsQuery request,
            CancellationToken cancellationToken)
        {
            var searchPredicate = SearchNormalizer.BuildTextSearchPredicate<UserGroup>(
                request.Keywords,
                x => x.Name,
                x => x.Description);

            var dbUserGroups = await userGroupRepository.GetPagingListAsync<GetUserGroupsResponse>(
                predicate: searchPredicate.AndAlso(x =>
                    (request.ExcludedUserGroupIds == null || request.ExcludedUserGroupIds.Count == 0 || !request.ExcludedUserGroupIds.Contains(x.Id)) &&
                    (!request.IsActive.HasValue || x.IsActive == request.IsActive.Value) &&
                    (request.UserGroupIds == null || request.UserGroupIds.Count == 0 || request.UserGroupIds.Contains(x.Id)) &&
                    (request.ExcludedUserGroupIds == null || request.ExcludedUserGroupIds.Count == 0 || !request.ExcludedUserGroupIds.Contains(x.Id))),
                orderBy: q => q.OrderByDescending(x => x.LastModifiedAt),
                includes: [
                    nameof(UserGroup.Members),
                $"{nameof(UserGroup.Members)}.{nameof(UserGroupMember.User)}",
                nameof(UserGroup.GroupRoles),
                $"{nameof(UserGroup.GroupRoles)}.{nameof(UserGroupRole.Role)}"
                ],
                page: request.Page,
                size: request.PageSize,
                cancellationToken: cancellationToken
            );

            return AppResponse<IPaginate<GetUserGroupsResponse>>.Success(dbUserGroups);
        }
    }
}
