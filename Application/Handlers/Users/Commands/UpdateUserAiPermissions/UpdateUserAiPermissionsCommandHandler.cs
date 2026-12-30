using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Users.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Users.Commands.UpdateUserAiPermissions;

public sealed class UpdateUserAiPermissionsCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository userRepository,
    IPolicyRepository policyRepository,
    IUserAiPermissionRepository userAiPermissionRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdateUserAiPermissionsCommand, AppResponse<UserAiPermissionsResponse>>
{
    public async Task<AppResponse<UserAiPermissionsResponse>> Handle(
        UpdateUserAiPermissionsCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.UserId,
            includes: [$"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"],
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (user is null)
            return AppResponse<UserAiPermissionsResponse>.Fail(
                MessageConstants.User.NotFound, statusCode: HttpStatusCode.NotFound);

        var targetIsSuperAdministrator = user.UserRoles.Any(ur =>
            string.Equals(ur.Role?.Code, nameof(AppRoleEnum.SuperAdministrator), StringComparison.OrdinalIgnoreCase));

        if (targetIsSuperAdministrator)
        {
            return currentUserService.IsSuperAdministrator
                ? AppResponse<UserAiPermissionsResponse>.Success(
                    UserAiPermissionsResponse.Create(user.Id, isSuperAdministrator: true, hasAiChat: true, new HashSet<string>(StringComparer.Ordinal)))
                : AppResponse<UserAiPermissionsResponse>.Fail(
                    HttpStatusCode.Forbidden.ToString(), statusCode: HttpStatusCode.Forbidden);
        }

        var desiredCodes = request.PermissionCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Where(Permissions.Ai.UserPermissionCodes.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var existing = await userAiPermissionRepository.GetAllAsync(
                predicate: x => x.UserId == user.Id,
                cancellationToken: ct);

            var toRemove = existing
                .Where(x => !desiredCodes.Contains(x.PermissionCode))
                .ToList();

            var existingCodes = existing
                .Select(x => x.PermissionCode)
                .ToHashSet(StringComparer.Ordinal);

            var toAdd = desiredCodes
                .Where(code => !existingCodes.Contains(code))
                .Select(code => new UserAiPermission
                {
                    UserId = user.Id,
                    PermissionCode = code
                })
                .ToList();

            if (toRemove.Count > 0)
                userAiPermissionRepository.RemoveRange(toRemove);

            if (toAdd.Count > 0)
                userAiPermissionRepository.AddRange(toAdd);

            await userAiPermissionRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        var hasAiChat = (await policyRepository.GetAllPoliciesByUserId(user.Id)).Contains(Permissions.Ai.Chat);

        return AppResponse<UserAiPermissionsResponse>.Success(
            UserAiPermissionsResponse.Create(user.Id, isSuperAdministrator: false, hasAiChat, desiredCodes));
    }
}
