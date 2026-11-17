using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Mapster;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.UserGroups.Commands.CreateUserGroup
{
    public class CreateUserGroupCommandHandler(
    IUserGroupRepository userGroupRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateUserGroupCommand, AppResponse>
    {
        public async Task<AppResponse> Handle(CreateUserGroupCommand request, CancellationToken cancellationToken)
        {

            var existingUserGroup = await userGroupRepository.AnyAsync(
                x => x.Name == request.Name.Trim(),
                cancellationToken
            );

            if (existingUserGroup)
            {
                return AppResponse.Fail(MessageConstants.UserGroup.AlreadyExists);
            }

            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var newUserGroup = request.Adapt<UserGroup>();
                newUserGroup.Name = request.Name.Trim();
                userGroupRepository.Add(newUserGroup);
                return await userGroupRepository.SaveChangesAsync(ct);
            }, cancellationToken: cancellationToken);

            return result >= 0
                ? AppResponse.Success(MessageConstants.UserGroup.CreatedSuccessfully)
                : AppResponse.Fail(MessageConstants.UserGroup.CreatedFailed);
        }
    }
}

