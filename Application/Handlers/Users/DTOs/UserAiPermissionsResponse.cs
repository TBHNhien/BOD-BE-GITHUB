using Application.Common.Constants;

namespace Application.Handlers.Users.DTOs;

public sealed record UserAiPermissionsResponse(
    ulong UserId,
    bool IsSuperAdministrator,
    bool HasAiChat,
    List<string> AssignedCodes,
    List<UserAiPermissionItemDto> Permissions)
{
    public static UserAiPermissionsResponse Create(
        ulong userId,
        bool isSuperAdministrator,
        bool hasAiChat,
        IReadOnlySet<string> assignedCodes)
    {
        var definitions = Application.Common.Constants.Permissions.Ai.GetUserPermissions();
        var items = definitions
            .Select(d => new UserAiPermissionItemDto(
                d.Code,
                d.Name,
                d.NameEn,
                d.Module,
                d.ModuleName,
                d.ModuleNameEn,
                IsAssigned: isSuperAdministrator || assignedCodes.Contains(d.Code)))
            .ToList();

        var effectiveCodes = items
            .Where(x => x.IsAssigned)
            .Select(x => x.Code)
            .ToList();

        return new UserAiPermissionsResponse(userId, isSuperAdministrator, isSuperAdministrator || hasAiChat, effectiveCodes, items);
    }
}

public sealed record UserAiPermissionItemDto(
    string Code,
    string Name,
    string NameEn,
    string Module,
    string ModuleName,
    string ModuleNameEn,
    bool IsAssigned);
