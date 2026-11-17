using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.UserGroups.Queries.GetUserGroupDetails
{
    public class GetUserGroupDetailsQueryHandler(
    IUserGroupRepository userGroupRepository
) : IRequestHandler<GetUserGroupDetailsQuery, AppResponse<GetUserGroupDetailsResponse>>
    {
        public async Task<AppResponse<GetUserGroupDetailsResponse>> Handle(
            GetUserGroupDetailsQuery request,
            CancellationToken cancellationToken)
        {
            var dbUserGroup = await userGroupRepository.FirstOrDefaultAsync<GetUserGroupDetailsResponse>(
                predicate: x => x.Id == request.Id,
                includes: [
                    nameof(UserGroup.Members),
                $"{nameof(UserGroup.Members)}.{nameof(UserGroupMember.User)}",
                nameof(UserGroup.GroupRoles),
                $"{nameof(UserGroup.GroupRoles)}.{nameof(UserGroupRole.Role)}"
                ],
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (dbUserGroup == null)
            {
                return AppResponse<GetUserGroupDetailsResponse>.Fail(MessageConstants.UserGroup.NotFound);
            }

            return AppResponse<GetUserGroupDetailsResponse>.Success(dbUserGroup);
        }
    }
}
