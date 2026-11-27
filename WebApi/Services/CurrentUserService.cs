using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Interfaces.Services;
using Domain.Enums;

namespace WebApi.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly HashSet<string> _roleCodes = new(StringComparer.OrdinalIgnoreCase);

    public CurrentUserService(IHttpContextAccessor? httpContextAccessor)
    {
        UserName = string.Empty;
        Email = string.Empty;

        var httpContext = httpContextAccessor?.HttpContext;
        if (httpContext?.User != null &&
            httpContext.User.Identity != null &&
            httpContext.User.Identity!.IsAuthenticated)
            FillCurrentUserInfoData(httpContext.User);

        RoleIds ??= [];
    }

    public ulong? UserId { get; set; }
    public string UserName { get; set; }
    public string Email { get; set; }
    public bool IsAuthenticated { get; set; }
    public List<ulong> RoleIds { get; set; }

    public bool IsSuperAdministrator =>
        _roleCodes.Contains(GetRoleCode(AppRoleEnum.SuperAdministrator));

    public bool IsAdmin => IsSuperAdministrator || _roleCodes.Contains(GetRoleCode(AppRoleEnum.Admin));

    public bool IsManager =>
        _roleCodes.Contains(GetRoleCode(AppRoleEnum.Manager));

    public bool IsStaff =>
        _roleCodes.Contains(GetRoleCode(AppRoleEnum.Staff));

    private void FillCurrentUserInfoData(ClaimsPrincipal claimsPrincipal)
    {
        var userIdStr =
            claimsPrincipal.FindFirstValue(JwtRegisteredClaimNames.Sub) ??
            claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (ulong.TryParse(userIdStr, out var userId))
            UserId = userId;

        UserName =
            claimsPrincipal.FindFirstValue(JwtRegisteredClaimNames.Name) ??
            claimsPrincipal.FindFirstValue(ClaimTypes.Name) ??
            string.Empty;

        Email =
            claimsPrincipal.FindFirstValue(JwtRegisteredClaimNames.Email) ??
            claimsPrincipal.FindFirstValue(ClaimTypes.Email) ??
            string.Empty;

        RoleIds = claimsPrincipal
            .FindAll("role_id")
            .Concat(claimsPrincipal.FindAll(ClaimTypes.Role)) 
            .Select(r => ulong.TryParse(r.Value, out var id) ? id : 0)
            .Where(id => id != 0)
            .Distinct()
            .ToList();

        _roleCodes.Clear();

        foreach (var roleCode in claimsPrincipal.FindAll("role_code").Select(x => x.Value))
        {
            if (!string.IsNullOrWhiteSpace(roleCode))
            {
                _roleCodes.Add(roleCode);
            }
        }

        IsAuthenticated = true;
    }

    private static string GetRoleCode(AppRoleEnum role)
        => role.ToString().ToUpperInvariant();
}
