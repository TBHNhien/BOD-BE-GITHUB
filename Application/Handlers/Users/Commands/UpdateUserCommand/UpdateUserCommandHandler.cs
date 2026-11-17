using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;
using System.Net;

namespace Application.Handlers.Users.Commands.UpdateUserCommand;

public class UpdateUserCommandHandler(
    IUnitOfWork uow,
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ICurrentUserService currentUserService,
    IUserAccountService userAccountService
) : IRequestHandler<UpdateUserCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var isSuperAdministrator = currentUserService.IsSuperAdministrator;
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => (request.IsCurrentUser ? currentUserService.UserId : request.Id) == x.Id,
            cancellationToken: cancellationToken
        );

        if (dbUser == null)
        {
            return request.IsCurrentUser
                ? AppResponse.Fail(MessageConstants.User.CannotUpdateProfile)
                : AppResponse.Fail(MessageConstants.User.NotFound);
        }

        if (request.RoleIds != null && request.RoleIds.Count > 1)
        {
            return AppResponse.Fail(MessageConstants.User.OnlyOneRole);
        }
        
        if (!string.IsNullOrWhiteSpace(request.FirstName)) dbUser.FirstName = request.FirstName;
        if (!string.IsNullOrWhiteSpace(request.LastName)) dbUser.LastName = request.LastName;
        if (!string.IsNullOrWhiteSpace(request.Address)) dbUser.Address = request.Address;
        if (!string.IsNullOrWhiteSpace(request.Cccd)) dbUser.Cccd = request.Cccd;
        if (request.Birthday.HasValue) dbUser.Birthday = request.Birthday.Value;
        if (request.Gender.HasValue) dbUser.Gender = request.Gender.Value;
        if (request.MaritalStatus.HasValue) dbUser.MaritalStatus = request.MaritalStatus.Value;
        if (request.AvatarId.HasValue) dbUser.AvatarId = request.AvatarId;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            var normalizedPhoneNumber = userAccountService.NormalizePhoneNumber(request.PhoneNumber);

            if (normalizedPhoneNumber != dbUser.PhoneNumber)
            {
                var conflictType = await userAccountService.GetConflictTypeAsync(
                    excludedUserId: dbUser.Id,
                    normalizedUserName: null,
                    normalizedEmail: null,
                    normalizedPhoneNumber: normalizedPhoneNumber,
                    cancellationToken: cancellationToken);

                if (conflictType == UserAccountConflictType.PhoneNumber)
                {
                    return AppResponse.Fail(MessageConstants.User.PhoneExists);
                }
            }

            dbUser.PhoneNumber = normalizedPhoneNumber;
        }
        
        if (!request.IsCurrentUser)
        {
            if (request.RoleIds == null || request.RoleIds.Count != 1) 
                return AppResponse.Fail(MessageConstants.User.OnlyOneRole);

            var singleRoleId = request.RoleIds.First();
            var targetRole = await roleRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == singleRoleId && x.IsActive,
                cancellationToken: cancellationToken);

            if (targetRole?.Name == nameof(AppRoleEnum.SuperAdministrator) && !isSuperAdministrator)
            {
                return AppResponse.Fail(
                    message: HttpStatusCode.Forbidden.ToString(),
                    statusCode: HttpStatusCode.Forbidden);
            }
            
            if (request.ManagerId == null || request.ManagerId == 0) 
                return AppResponse.Fail(MessageConstants.User.ManagerRequired);
            
            if (request.ManagerId == dbUser.Id)
                return AppResponse.Fail(MessageConstants.User.CannotBeOwnManager);

            var managerExists = await userRepository.AnyAsync(
                predicate: x => x.Id == request.ManagerId,
                cancellationToken: cancellationToken
            );
            
            if (!managerExists)
                return AppResponse.Fail(MessageConstants.User.ManagerNotFound);

            dbUser.ManagerId = request.ManagerId;
        }

        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                dbUser.ConcurrencyStamp = Guid.NewGuid().ToString();
                if (!request.IsCurrentUser && dbUser.Id != 1)
                {
                    if (request.RoleIds != null && request.RoleIds.Any())
                    {
                        var singleRoleId = request.RoleIds.First();
                        await userAccountService.ReplaceSingleRoleAsync(
                            dbUser,
                            singleRoleId,
                            isSuperAdministrator,
                            ct);
                    }

                    dbUser.Status = request.Status ? UserStatusEnum.Verified : UserStatusEnum.Disabled;
                }

                return await userRepository.SaveChangesAsync(ct);
            },
            cancellationToken: cancellationToken
        );

        return result >= 0
            ? AppResponse.Success(MessageConstants.User.Success)
            : AppResponse.Fail(MessageConstants.User.Fail);
    }
}
