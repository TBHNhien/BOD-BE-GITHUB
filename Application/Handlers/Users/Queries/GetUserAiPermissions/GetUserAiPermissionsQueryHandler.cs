using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Users.DTOs;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Users.Queries.GetUserAiPermissions;

public sealed class GetUserAiPermissionsQueryHandler(
    IUserRepository userRepository,
    IPolicyRepository policyRepository,
    IUserAiPermissionRepository userAiPermissionRepository)
    : IRequestHandler<GetUserAiPermissionsQuery, AppResponse<UserAiPermissionsResponse>>
{
    public async Task<AppResponse<UserAiPermissionsResponse>> Handle(
        GetUserAiPermissionsQuery request,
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

        var isSuperAdministrator = user.UserRoles.Any(ur =>
            string.Equals(ur.Role?.Code, nameof(AppRoleEnum.SuperAdministrator), StringComparison.OrdinalIgnoreCase));

        var hasAiChat = isSuperAdministrator ||
            (await policyRepository.GetAllPoliciesByUserId(user.Id)).Contains(Permissions.Ai.Chat);

        var assignedCodes = isSuperAdministrator
            ? new HashSet<string>(StringComparer.Ordinal)
            : (await userAiPermissionRepository.GetPermissionCodesByUserIdAsync(user.Id, cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

        return AppResponse<UserAiPermissionsResponse>.Success(
            UserAiPermissionsResponse.Create(user.Id, isSuperAdministrator, hasAiChat, assignedCodes));
    }
}
