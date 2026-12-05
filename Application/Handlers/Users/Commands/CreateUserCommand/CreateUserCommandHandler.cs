using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Enums;
using System.Net;
using MediatR;

namespace Application.Handlers.Users.Commands.CreateUserCommand;

public class CreateUserCommandHandler(
    IUnitOfWork uow,
    IRoleRepository roleRepository,
    ICurrentUserService currentUserService,
    IUserAccountService userAccountService
) : IRequestHandler<CreateUserCommand, AppResponse>
{
    public async Task<AppResponse> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var isSuperAdministrator = currentUserService.IsSuperAdministrator;
        var normalizedUsername = userAccountService.NormalizeUserName(request.Username);
        var normalizedEmail = userAccountService.NormalizeEmail(request.Email);
        var normalizedPhoneNumber = userAccountService.NormalizePhoneNumber(request.PhoneNumber);
        var conflictType = await userAccountService.GetConflictTypeAsync(
            excludedUserId: null,
            normalizedUserName: normalizedUsername,
            normalizedEmail: normalizedEmail,
            normalizedPhoneNumber: normalizedPhoneNumber,
            cancellationToken: cancellationToken);

        if (conflictType != UserAccountConflictType.None)
        {
            return AppResponse.Fail(MapConflictMessage(conflictType));
        }

        if (request.RoleIds?.Count > 0)
        {
            var targetRole = await roleRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.RoleIds.First() && x.IsActive,
                cancellationToken: cancellationToken);

            if (targetRole?.Name == nameof(AppRoleEnum.SuperAdministrator) && !isSuperAdministrator)
            {
                return AppResponse.Fail(
                    message: HttpStatusCode.Forbidden.ToString(),
                    statusCode: HttpStatusCode.Forbidden);
            }
        }

        var result = await uow.ExecuteInTransactionAsync(
            async ct =>
            {
                var dbUser = await userAccountService.CreateAsync(new CreateUserAccountRequest
                {
                    UserName = request.Username,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Password = request.Password,
                    Status = request.Status ? UserStatusEnum.Verified : UserStatusEnum.Disabled,
                    AvatarId = request.AvatarId,
                    RoleId = request.RoleIds?.FirstOrDefault(),
                    AllowSuperAdministratorRoleAssignment = isSuperAdministrator
                }, ct);

                return dbUser.Id > 0 ? 1 : 0;
            },
            cancellationToken: cancellationToken
        );

        return result >= 0 
            ? AppResponse.Success(MessageConstants.User.Success) 
            : AppResponse.Fail(MessageConstants.User.Fail);
    }

    private static string MapConflictMessage(UserAccountConflictType conflictType)
    {
        return conflictType switch
        {
            UserAccountConflictType.UserName => MessageConstants.User.UserNameExists,
            UserAccountConflictType.Email => MessageConstants.User.EmailExists,
            UserAccountConflictType.PhoneNumber => MessageConstants.User.PhoneExists,
            _ => MessageConstants.User.Fail
        };
    }
}
