using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Enums;
using System.Net;
using System.Text.RegularExpressions;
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
        var resolvedUsername = await ResolveUsernameAsync(request.Username, request.Email, cancellationToken);
        var normalizedUsername = userAccountService.NormalizeUserName(resolvedUsername);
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
                    UserName = resolvedUsername,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    FirstName = request.FirstName?.Trim(),
                    LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim(),
                    Salutation = request.Salutation,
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

    private async Task<string> ResolveUsernameAsync(string? requestedUsername, string? email, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(requestedUsername))
            return requestedUsername.Trim();

        var localPart = (email ?? string.Empty).Split('@')[0];
        var baseName = Regex.Replace(localPart, @"[^a-zA-Z0-9_]", "_").Trim('_');
        if (string.IsNullOrEmpty(baseName))
            baseName = "user";

        var candidate = baseName;
        for (var i = 0; i < 5; i++)
        {
            var conflict = await userAccountService.GetConflictTypeAsync(
                excludedUserId: null,
                normalizedUserName: userAccountService.NormalizeUserName(candidate),
                normalizedEmail: null,
                normalizedPhoneNumber: null,
                cancellationToken: ct);
            if (conflict != UserAccountConflictType.UserName)
                return candidate;

            candidate = $"{baseName}_{Guid.NewGuid().ToString("N")[..6]}";
        }

        return $"{baseName}_{Guid.NewGuid().ToString("N")[..8]}";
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
