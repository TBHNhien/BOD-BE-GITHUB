using Application.Common.Configs;
using Application.Common.Constants;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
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
    IOrgUnitRepository orgUnitRepository,
    IResourceRoleRepository resourceRoleRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    ILookupNormalizer normalizer,
    IUnitOfWork unitOfWork
) : IRequestHandler<SeedDefaultDataCommand>
{
    private const string AdminUserName = "admin";
    private const string AdminEmail = "admin@mebisoft.vn";
    private const string AdminPasswordHash =
        "AQAAAAIAAYagAAAAEOSEC+nVdNWGNGOyLZDhxjkArT4XREZfz3yAVkVi/7ADEfCy8U/p9cQ2uXTOqXcm4A==";

    private readonly AppConfig _appConfig = appConfigOptions.Value;

    public async Task Handle(SeedDefaultDataCommand request, CancellationToken cancellationToken)
    {
        await SeedPolicy(cancellationToken);
        var roles = await SeedRoles(cancellationToken);

        await SeedRolePermissions(roles, cancellationToken);

        var users = await SeedAdminUsers(cancellationToken);

        await SeedUserRoles(users, roles, cancellationToken);

        await SeedDefaultSettings(cancellationToken);

        await SeedDefaultOrgUnits(cancellationToken);

        await SeedDefaultResourceRoles(cancellationToken);

        await SeedDefaultCompanyExpenseCategories(cancellationToken);

        await unitOfWork.ExecuteInTransactionAsync(SeedAdminUserAsync, cancellationToken: cancellationToken);
    }

    private static readonly Dictionary<string, (string vi, string en)> _map = new()
    {
        { nameof(AppRoleEnum.SuperAdministrator), ("Quản trị viên hệ thống", "Super Administrator") }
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
        var seededRoles = new Dictionary<string, ApplicationRole>();

        foreach (var role in Permissions.RolePermissionMatrix.Matrix.Keys)
        {
            var roleName = role.ToString();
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
                seededRoles.Add(code, existingRole);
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
                seededRoles.Add(code, newRole);
            }
        }

        await roleRepository.SaveChangesAsync(ct);

        return seededRoles;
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

    private async Task SeedAdminUserAsync(CancellationToken ct)
    {
        await roleRepository.AcquireCodeAllocationLockAsync(ct);

        if (await userRepository.ExistsIncludingDeletedAsync(AdminUserName, AdminEmail, ct))
            return;

        const string adminRoleCode = "ADMIN";
        var role = await roleRepository.FirstOrDefaultAsync(
            predicate: x => x.Code != null && x.Code.ToUpper() == adminRoleCode,
            cancellationToken: ct);
        var permissionCodes = Permissions.RolePermissionMatrix.Matrix[AppRoleEnum.SuperAdministrator];
        var policies = await policyRepository.GetAllAsync(
            predicate: x => permissionCodes.Contains(x.Code),
            cancellationToken: ct);

        if (role == null)
        {
            role = new ApplicationRole
            {
                Code = adminRoleCode,
                Name = "Quản trị viên",
                NameEn = "Administrator",
                NormalizedName = normalizer.NormalizeName(nameof(AppRoleEnum.Admin)),
                IsActive = true
            };

            roleRepository.Add(role);
            rolePolicyRepository.AddRange(policies.Select(policy => new RolePolicy
            {
                Role = role,
                PolicyId = policy.Id
            }));
        }
        else
        {
            var assignedPolicies = await rolePolicyRepository.GetAllAsync(
                predicate: x => x.RoleId == role.Id,
                cancellationToken: ct);
            if (!role.IsActive || !policies.All(policy => assignedPolicies.Any(x => x.PolicyId == policy.Id)))
                throw new InvalidOperationException("The existing ADMIN role is inactive or missing required policies.");
        }

        var admin = new ApplicationUser
        {
            UserName = AdminUserName,
            NormalizedUserName = normalizer.NormalizeName(AdminUserName),
            Email = AdminEmail,
            NormalizedEmail = normalizer.NormalizeEmail(AdminEmail),
            FirstName = "Admin",
            SecurityStamp = Guid.NewGuid().ToString(),
            Status = UserStatusEnum.Verified,
            PasswordHash = AdminPasswordHash
        };

        userRepository.Add(admin);
        roleRepository.AddUserRole(new ApplicationUserRole { User = admin, Role = role });
    }
    #endregion

    #region USER ROLES
    private async Task SeedUserRoles(
        Dictionary<string, ApplicationUser> users,
        Dictionary<string, ApplicationRole> roles,
        CancellationToken ct)
    {
        await AssignUserRole(users["root"], roles[nameof(AppRoleEnum.SuperAdministrator).ToUpperInvariant()], ct);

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

    #region ORG UNITS
    private async Task SeedDefaultOrgUnits(CancellationToken ct)
    {
        if (await orgUnitRepository.AnyIncludingDeletedAsync(ct))
            return;

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var bod = new OrgUnit
            {
                Code = "BOD",
                Name = "Hội đồng quản trị",
                NameEn = "Board of Directors",
                Headcount = 0,
                DisplayOrder = 1,
                IsActive = true
            };
            orgUnitRepository.Add(bod);
            await orgUnitRepository.SaveChangesAsync(token);

            var ceo = new OrgUnit
            {
                Code = "CEO",
                Name = "Giám đốc điều hành",
                NameEn = "Chief Executive Officer",
                ParentId = bod.Id,
                Headcount = 0,
                DisplayOrder = 1,
                IsActive = true
            };
            orgUnitRepository.Add(ceo);
            await orgUnitRepository.SaveChangesAsync(token);

            orgUnitRepository.AddRange(
            [
                new OrgUnit
                {
                    Code = "BAN_DIEU_HANH",
                    Name = "BAN ĐIỀU HÀNH",
                    NameEn = "Executive Management",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 1,
                    IsActive = true
                },
                new OrgUnit
                {
                    Code = "KE_TOAN_HCNS_LEGAL",
                    Name = "KẾ TOÁN & HCNS & LEGAL",
                    NameEn = "Accounting, HR & Legal",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 2,
                    IsActive = true
                },
                new OrgUnit
                {
                    Code = "QLDA_PTSP",
                    Name = "QUẢN LÝ DỰ ÁN VÀ PHÁT TRIỂN SẢN PHẨM",
                    NameEn = "Project Management & Product Development",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 3,
                    IsActive = true
                },
                new OrgUnit
                {
                    Code = "PROJECT_BASE",
                    Name = "PROJECT BASE (DỰ ÁN)",
                    NameEn = "Project Base",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 4,
                    IsActive = true
                },
                new OrgUnit
                {
                    Code = "SAAS_MEBIOS",
                    Name = "SAAS PRODUCT & MEBI-OS",
                    NameEn = "SaaS Product & Mebi-OS",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 5,
                    IsActive = true
                },
                new OrgUnit
                {
                    Code = "KD_CDS_XA_PHUONG",
                    Name = "Team kinh doanh & chuyển đổi số Xã/Phường",
                    NameEn = "Sales & Commune/Ward Digital Transformation",
                    ParentId = ceo.Id,
                    Headcount = 0,
                    DisplayOrder = 6,
                    IsActive = true
                }
            ]);

            await orgUnitRepository.SaveChangesAsync(token);
        }, cancellationToken: ct);
    }
    #endregion

    #region RESOURCE ROLES
    private async Task SeedDefaultResourceRoles(CancellationToken ct)
    {
        if (await resourceRoleRepository.AnyIncludingDeletedAsync(ct))
            return;

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            resourceRoleRepository.AddRange(
            [
                new ResourceRole { Code = "DEV", Name = "DEV", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 1, IsActive = true },
                new ResourceRole { Code = "BA", Name = "BA", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 2, IsActive = true },
                new ResourceRole { Code = "QA", Name = "QA", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 3, IsActive = true },
                new ResourceRole { Code = "IMPLEMENTATION", Name = "Triển khai", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 4, IsActive = true },
                new ResourceRole { Code = "SUPPORT_OPS", Name = "Hỗ trợ & vận hành", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 5, IsActive = true },
                new ResourceRole { Code = "PMO", Name = "PMO", DefaultUnitCost = 0m, Currency = "VND", SortOrder = 6, IsActive = true }
            ]);

            await resourceRoleRepository.SaveChangesAsync(token);
        }, cancellationToken: ct);
    }
    #endregion

    #region COMPANY EXPENSE CATEGORIES
    private async Task SeedDefaultCompanyExpenseCategories(CancellationToken ct)
    {
        if (await companyExpenseCategoryRepository.AnyAsync(cancellationToken: ct))
            return;

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            companyExpenseCategoryRepository.AddRange(
            [
                new CompanyExpenseCategory { Code = "salary", Name = "Lương / Nhân sự", SortOrder = 1, IsActive = true },
                new CompanyExpenseCategory { Code = "operations", Name = "Vận hành", SortOrder = 2, IsActive = true },
                new CompanyExpenseCategory { Code = "infrastructure", Name = "Hạ tầng", SortOrder = 3, IsActive = true },
                new CompanyExpenseCategory { Code = "commission", Name = "Hoa hồng", SortOrder = 4, IsActive = true },
                new CompanyExpenseCategory { Code = "other", Name = "Khác", SortOrder = 5, IsActive = true }
            ]);

            await companyExpenseCategoryRepository.SaveChangesAsync(token);
        }, cancellationToken: ct);
    }
    #endregion
}
