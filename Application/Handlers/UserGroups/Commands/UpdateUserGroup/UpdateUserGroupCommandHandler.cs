using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Mapster;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.UserGroups.Commands.UpdateUserGroup
{
    public class UpdateUserGroupCommandHandler(
    IUserGroupRepository userGroupRepository,
    IUserRepository userRepository,
    IRoleRepository roleRepository
) : IRequestHandler<UpdateUserGroupCommand, AppResponse>
    {
        public async Task<AppResponse> Handle(UpdateUserGroupCommand request, CancellationToken cancellationToken)
        {
            var dbUserGroup = await userGroupRepository.FirstOrDefaultAsync(
                x => request.Id == x.Id,
                [
                    $"{nameof(UserGroup.Members)}",
                $"{nameof(UserGroup.GroupRoles)}"
                ],
                cancellationToken: cancellationToken
            );

            if (dbUserGroup == null) return AppResponse.Fail(MessageConstants.UserGroup.NotFound);

            var userGroupExists = await userGroupRepository.FirstOrDefaultAsync(
                predicate: x => x.Id != dbUserGroup.Id && x.Name == request.Name.Trim(),
                cancellationToken: cancellationToken
            );
            if (userGroupExists != null) return AppResponse.Fail(MessageConstants.UserGroup.AlreadyExists);

            dbUserGroup = request.Adapt(dbUserGroup);
            dbUserGroup.Name = request.Name.Trim();

            dbUserGroup.Members.Clear();
            dbUserGroup.GroupRoles.Clear();

            var newUsers = await userRepository.GetAllAsync(
                predicate: x => request.UserIds.Contains(x.Id),
                cancellationToken: cancellationToken
            );

            dbUserGroup.Members = newUsers.Select(x => new UserGroupMember
            {
                UserId = x.Id,
                UserGroupId = dbUserGroup.Id
            }).ToList();

            var newRoles = await roleRepository.GetAllAsync(
                predicate: x => request.RoleIds.Contains(x.Id),
                cancellationToken: cancellationToken
            );

            dbUserGroup.GroupRoles = newRoles.Select(x => new UserGroupRole
            {
                RoleId = x.Id,
                UserGroupId = dbUserGroup.Id
            }).ToList();

            var result = await userGroupRepository.SaveChangesAsync(cancellationToken);

            return result >= 0
                ? AppResponse.Success(MessageConstants.UserGroup.UpdatedSuccessfully)
                : AppResponse.Fail(MessageConstants.UserGroup.UpdatedFailed);
        }
    }
}

