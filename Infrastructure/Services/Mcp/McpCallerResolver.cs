using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.System;
using Domain.Enums;

namespace Infrastructure.Services.Mcp;

public sealed class McpCallerResolver(
    IUserRepository userRepository,
    IPolicyRepository policyRepository,
    IUserAiPermissionRepository userAiPermissionRepository) : IMcpCallerResolver
{
    // Scoped: one request asks more than once and gets one answer.
    private readonly Dictionary<ulong, McpCallerPermissions?> _resolved = [];

    public async Task<McpCallerPermissions?> ResolveAsync(ulong userId, CancellationToken cancellationToken = default)
    {
        if (!_resolved.TryGetValue(userId, out var caller))
            _resolved[userId] = caller = await LoadAsync(userId, cancellationToken);

        return caller;
    }

    private async Task<McpCallerPermissions?> LoadAsync(ulong userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == userId,
            includes: [$"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"],
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (user is null || AccountLoginGuard.GetRejectionMessage(user) is not null)
            return null;

        var roleCodes = user.UserRoles
            .Select(x => x.Role?.Code)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (roleCodes.Contains(nameof(AppRoleEnum.SuperAdministrator)))
            return new McpCallerPermissions(
                userId, true, DocumentAccessLevel.SUPER_ADMIN, new HashSet<string>(StringComparer.Ordinal));

        var maxAccessLevel =
            roleCodes.Contains(nameof(AppRoleEnum.Admin)) ? DocumentAccessLevel.ADMIN
            : roleCodes.Contains(nameof(AppRoleEnum.Manager)) ? DocumentAccessLevel.MANAGER
            : DocumentAccessLevel.ALL;

        var policies = (await policyRepository.GetAllPoliciesByUserId(userId))
            .Where(code => !Permissions.Ai.UserPermissionCodes.Contains(code))
            .ToHashSet(StringComparer.Ordinal);

        var userAiPermissions = await userAiPermissionRepository.GetPermissionCodesByUserIdAsync(userId, cancellationToken);
        foreach (var code in userAiPermissions)
        {
            if (Permissions.Ai.UserPermissionCodes.Contains(code))
                policies.Add(code);
        }

        return new McpCallerPermissions(userId, false, maxAccessLevel, policies);
    }
}
