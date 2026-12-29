using Application.Common.Localization;
using Application.Interfaces.Services;
using Domain.Enums;

namespace Infrastructure.Services;

public class RoleLocalizationService : IRoleLocalizationService
{
    public string GetRoleName(string roleName) => roleName switch
    {
        nameof(AppRoleEnum.SuperAdministrator) => L.Get("Role_SuperAdministrator"),
        nameof(AppRoleEnum.Manager) => L.Get("Role_Manager"),
        nameof(AppRoleEnum.Staff) => L.Get("Role_Staff"),
        _ => roleName
    };
}