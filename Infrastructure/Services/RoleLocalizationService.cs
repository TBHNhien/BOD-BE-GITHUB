using Application.Interfaces.Services;
using Domain.Enums;
using System.Globalization;

namespace Infrastructure.Services;

public class RoleLocalizationService : IRoleLocalizationService
{
    private readonly string _lang;

    public RoleLocalizationService()
    {
        _lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    }

    private static readonly Dictionary<string, (string vi, string en)> _map = new()
    {
        { nameof(AppRoleEnum.SuperAdministrator), ("Quản trị viên hệ thống", "Super Administrator") },
        { nameof(AppRoleEnum.Manager), ("Cửa hàng trưởng", "Manager") },
        { nameof(AppRoleEnum.Staff), ("Nhân viên", "Staff") }
    };

    public string GetRoleName(string roleName)
    {
        if (!_map.TryGetValue(roleName, out var translation))
            return roleName;

        return _lang == "en"
            ? translation.en
            : translation.vi;
    }
}