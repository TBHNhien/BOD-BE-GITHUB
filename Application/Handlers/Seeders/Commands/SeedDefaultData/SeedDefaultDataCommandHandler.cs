using Application.Common.Configs;
using Application.Common.Constants;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Seeders.Commands.SeedDefaultData;

public class SeedDefaultDataCommandHandler(
    IOptions<AppConfig> appConfigOptions,
    IRoleRepository roleRepository,
    IUserRepository userRepository,
    ISettingRepository settingRepository,
    IPolicyRepository policyRepository,
    IRolePolicyRepository rolePolicyRepository,
    ILookupNormalizer normalizer
) : IRequestHandler<SeedDefaultDataCommand>
{
    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task Handle(SeedDefaultDataCommand request, CancellationToken cancellationToken)
    {
        await SeedPolicy(cancellationToken);
        var roles = await SeedRoles(cancellationToken);

        await SeedRolePermissions(roles, cancellationToken);

        var users = await SeedAdminUsers(cancellationToken);

        await SeedUserRoles(users, roles, cancellationToken);

        await SeedDefaultSettings(cancellationToken);
    }

    private static readonly Dictionary<string, (string vi, string en)> _map = new()
{
    { nameof(AppRoleEnum.SuperAdministrator), ("Quản trị viên hệ thống", "Super Administrator") },
    { nameof(AppRoleEnum.Manager), ("Cửa hàng trưởng", "Manager") },
    { nameof(AppRoleEnum.Staff), ("Nhân viên", "Staff") }
};

    public string GetRoleName(string roleName, string lang)
    {
        if (!_map.TryGetValue(roleName, out var translation))
            return roleName;

        return lang == "en"
            ? translation.en
            : translation.vi;
    }

    #region ROLES
    private async Task<Dictionary<string, ApplicationRole>> SeedRoles(CancellationToken ct)
    {
        var rolesInDb = await roleRepository.GetAllAsync(cancellationToken: ct);

        foreach (var roleName in Enum.GetNames(typeof(AppRoleEnum)))
        {
            var code = roleName.ToUpperInvariant();
            var normalizedName = normalizer.NormalizeName(roleName);
            // A custom role may share the display name of a system role.
            var existingRole = rolesInDb.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase))
                ?? rolesInDb.FirstOrDefault(x => x.NormalizedName == normalizedName ||
                    (string.IsNullOrEmpty(x.Code) && x.Name == roleName));

            var name = GetRoleName(roleName, "vi");
            var nameEn = GetRoleName(roleName, "en");

            if (existingRole != null)
            {
                existingRole.Code = code;
                existingRole.Name = name;
                existingRole.NameEn = nameEn;
                existingRole.NormalizedName = normalizedName;
                existingRole.IsActive = true;

                roleRepository.Update(existingRole);
            }
            else
            {
                var newRole = new ApplicationRole
                {
                    Code = code,
                    Name = name,
                    NameEn = nameEn,
                    NormalizedName = normalizedName,
                    IsActive = true
                };

                roleRepository.Add(newRole);
                rolesInDb.Add(newRole);
            }
        }

        await roleRepository.SaveChangesAsync(ct);

        var updatedRoles = rolesInDb
           .Where(x => !string.IsNullOrEmpty(x.Code))
           .ToDictionary(x => x.Code!, x => x);

        return updatedRoles;
    }
    #endregion

    #region PERMISSIONS
    private async Task SeedPolicy(CancellationToken ct)
    {
        var allPermissions = Permissions.GetAll();
        var permissionCodes = allPermissions.Select(x => x.Code).ToHashSet();

        var existingPolicies = await policyRepository.GetAllAsync(cancellationToken: ct);
        var policyDict = existingPolicies
            .GroupBy(x => x.Code)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var p in allPermissions)
        {
            if (!policyDict.TryGetValue(p.Code, out var exists))
            {
                policyRepository.Add(new Policy
                {
                    Code = p.Code,
                    Name = p.Name,
                    Module = p.Module,
                    IsActive = true,
                    IsSystemPolicy = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                var changed = false;

                if (exists.Name != p.Name)
                {
                    exists.Name = p.Name;
                    changed = true;
                }

                if (exists.Module != p.Module)
                {
                    exists.Module = p.Module;
                    changed = true;
                }

                if (changed)
                    exists.LastModifiedAt = DateTime.UtcNow;
            }
        }

        var policiesToDelete = existingPolicies
            .Where(p => !permissionCodes.Contains(p.Code))
            .ToList();

        if (policiesToDelete.Any())
            policyRepository.RemoveRange(policiesToDelete);

        await policyRepository.SaveChangesAsync(ct);
    }

    private async Task SeedRolePermissions(
        Dictionary<string, ApplicationRole> roles,
        CancellationToken ct)
    {
        var allPolicies = await policyRepository.GetAllAsync(cancellationToken: ct);

        foreach (var roleMatrix in Permissions.RolePermissionMatrix.Matrix)
        {
            var roleEnum = roleMatrix.Key;
            var permissionCodes = roleMatrix.Value;

            if (!roles.TryGetValue(roleEnum.ToString().ToUpperInvariant(), out var role))
                continue;

            var policies = allPolicies
                .Where(p => permissionCodes.Contains(p.Code))
                .ToList();

            await AssignPolicies(role, policies, ct);
        }

        await rolePolicyRepository.SaveChangesAsync(ct);
    }

    private async Task AssignPolicies(
        ApplicationRole role,
        IEnumerable<Policy> policies,
        CancellationToken ct)
    {
        var existing = await rolePolicyRepository.GetAllAsync(
            predicate: x => x.RoleId == role.Id,
            cancellationToken: ct);

        var existingPolicyIds = existing.Select(x => x.PolicyId).ToHashSet();
        var newPolicyIds = policies.Select(x => x.Id).ToHashSet();

        var toRemove = existing
            .Where(x => !newPolicyIds.Contains(x.PolicyId))
            .ToList();

        if (toRemove.Any())
            rolePolicyRepository.RemoveRange(toRemove);

        var toAdd = newPolicyIds
            .Where(id => !existingPolicyIds.Contains(id))
            .Select(id => new RolePolicy
            {
                RoleId = role.Id,
                PolicyId = id
            })
            .ToList();

        if (toAdd.Any())
            rolePolicyRepository.AddRange(toAdd);
    }
    #endregion

    #region USERS
    private async Task<Dictionary<string, ApplicationUser>> SeedAdminUsers(CancellationToken ct)
    {
        var users = new Dictionary<string, ApplicationUser>();

        var root = await userRepository.FirstOrDefaultAsync(predicate: x => x.UserName == "root", cancellationToken: ct);

        var hasher = new PasswordHasher<ApplicationUser>();

        if (root == null)
        {
            root = new ApplicationUser
            {
                UserName = "root",
                NormalizedUserName = "ROOT",
                Email = "root@mebisoft.vn",
                NormalizedEmail = "ROOT@MEBISOFT.VN",
                FirstName = "Super",
                LastName = "Administrator",
                SecurityStamp = Guid.NewGuid().ToString(),
                Status = UserStatusEnum.Verified
            };

            root.PasswordHash = hasher.HashPassword(root, _appConfig.RootUserPassword);
            userRepository.Add(root);
        }
        else
        {
            root.Status = UserStatusEnum.Verified;
            root.PasswordHash = hasher.HashPassword(root, _appConfig.RootUserPassword);
        }

        users["root"] = root;

        return users;
    }
    #endregion

    #region USER ROLES
    private async Task SeedUserRoles(
        Dictionary<string, ApplicationUser> users,
        Dictionary<string, ApplicationRole> roles,
        CancellationToken ct)
    {
        await AssignUserRole(users["root"], roles[nameof(AppRoleEnum.SuperAdministrator).ToUpper()], ct);

        await userRepository.SaveChangesAsync();
    }

    private async Task AssignUserRole(
        ApplicationUser user,
        ApplicationRole role,
        CancellationToken ct)
    {
        var exists = await roleRepository.AnyUserRolesAsync(
            x => x.UserId == user.Id && x.RoleId == role.Id,
            ct);

        if (!exists)
        {
            var userRole = new ApplicationUserRole
            {
                UserId = user.Id,
                User = user,
                RoleId = role.Id,
                Role = role
            };

            roleRepository.AddUserRole(userRole);
        }
    }
    #endregion

    #region SETTINGS
    private async Task SeedDefaultSettings(CancellationToken ct)
    {
        if (!await settingRepository.AnyAsync(cancellationToken: ct))
        {
            settingRepository.Add(new Setting
            {
                WebsiteName = _appConfig.ProjectName!,
                WebsiteOwner = _appConfig.ProjectName!,
                Location = "10.817004419985118, 106.65661427385953"
            });

            await settingRepository.SaveChangesAsync(ct);
        }
    }
    #endregion
}
