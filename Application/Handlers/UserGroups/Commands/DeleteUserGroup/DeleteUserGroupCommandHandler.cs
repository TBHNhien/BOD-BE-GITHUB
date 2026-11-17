using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.UserGroups.Commands.DeleteUserGroup
{
    public class DeleteUserGroupCommandHandler(
    IUserGroupRepository userGroupRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<DeleteUserGroupCommand, AppResponse>
    {
        public async Task<AppResponse> Handle(DeleteUserGroupCommand request, CancellationToken cancellationToken)
        {
            var dbUserGroup = await userGroupRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                cancellationToken: cancellationToken
            );

            if (dbUserGroup == null)
            {
                return AppResponse.Fail(MessageConstants.UserGroup.NotFound);
            }

            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                userGroupRepository.Remove(dbUserGroup);
                return await userGroupRepository.SaveChangesAsync(ct);
            }, cancellationToken: cancellationToken);

            return result >= 0
                ? AppResponse.Success(MessageConstants.UserGroup.DeletedSuccessfully)
                : AppResponse.Fail(MessageConstants.UserGroup.DeletedFailed);
        }
    }
}

