using Microsoft.AspNetCore.Authorization;

namespace Infrastructure.Security.Authorization;

/// <summary>
/// Requirement for permission/policy checking
/// </summary>
public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public PermissionRequirement(string permission)
    {
        Permission = permission;
    }
}