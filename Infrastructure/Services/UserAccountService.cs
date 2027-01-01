using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class UserAccountService(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IDbContextResolver dbContextResolver,
    IHelperService helperService) : IUserAccountService
{
    public string NormalizeUserName(string userName)
    {
        return userName.Trim().ToLowerInvariant();
    }

    public string? NormalizeEmail(string? email)
    {
        return string.IsNullOrWhiteSpace(email)
            ? null
            : email.Trim().ToLowerInvariant();
    }

    public string? NormalizePhoneNumber(string? phoneNumber)
    {
        return string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : phoneNumber.Replace(" ", string.Empty).Trim();
    }

    public async Task<UserAccountConflictType> GetConflictTypeAsync(
        ulong? excludedUserId,
        string? normalizedUserName,
        string? normalizedEmail,
        string? normalizedPhoneNumber,
        CancellationToken cancellationToken = default)
    {
        var context = dbContextResolver.Resolve<ApplicationUser>() as MebiCoreDbContext
            ?? throw new InvalidOperationException($"DbContext is not a {nameof(MebiCoreDbContext)}.");

        var dbUser = await context.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x =>
                    x.DeletedAt == null &&
                    (!excludedUserId.HasValue || x.Id != excludedUserId.Value) &&
                    (
                        (!string.IsNullOrEmpty(normalizedUserName) &&
                         x.UserName != null &&
                         x.UserName.ToLower() == normalizedUserName) ||
                        (!string.IsNullOrEmpty(normalizedEmail) &&
                         x.Email != null &&
                         x.Email.ToLower() == normalizedEmail) ||
                        (!string.IsNullOrEmpty(normalizedPhoneNumber) &&
                         x.PhoneNumber == normalizedPhoneNumber)
                    ),
                cancellationToken);

        if (dbUser == null)
        {
            return UserAccountConflictType.None;
        }

        if (!string.IsNullOrEmpty(normalizedUserName) &&
            string.Equals(dbUser.UserName, normalizedUserName, StringComparison.OrdinalIgnoreCase))
        {
            return UserAccountConflictType.UserName;
        }

        if (!string.IsNullOrEmpty(normalizedEmail) &&
            string.Equals(dbUser.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            return UserAccountConflictType.Email;
        }

        if (!string.IsNullOrEmpty(normalizedPhoneNumber) &&
            string.Equals(dbUser.PhoneNumber, normalizedPhoneNumber, StringComparison.OrdinalIgnoreCase))
        {
            return UserAccountConflictType.PhoneNumber;
        }

        return UserAccountConflictType.None;
    }

    public async Task<ApplicationUser> CreateAsync(
        CreateUserAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedUserName = NormalizeUserName(request.UserName);
        var normalizedEmail = NormalizeEmail(request.Email);
        var normalizedPhoneNumber = NormalizePhoneNumber(request.PhoneNumber);

        var dbUser = new ApplicationUser
        {
            UserName = normalizedUserName,
            Email = normalizedEmail,
            NormalizedUserName = normalizedUserName.ToUpperInvariant(),
            NormalizedEmail = normalizedEmail?.ToUpperInvariant(),
            PhoneNumber = normalizedPhoneNumber,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Salutation = request.Salutation,
            IsActive = request.IsActive,
            Status = request.Status,
            AvatarId = request.AvatarId,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };

        var password = string.IsNullOrWhiteSpace(request.Password)
            ? helperService.GetRandomString()
            : request.Password;

        var hasher = new PasswordHasher<ApplicationUser>();
        dbUser.PasswordHash = hasher.HashPassword(dbUser, password);

        userRepository.Add(dbUser);
        await userRepository.SaveChangesAsync(cancellationToken);

        if (request.RoleId.HasValue)
        {
            await ReplaceSingleRoleAsync(
                dbUser,
                request.RoleId.Value,
                request.AllowSuperAdministratorRoleAssignment,
                cancellationToken);
            await userRepository.SaveChangesAsync(cancellationToken);
        }

        return dbUser;
    }

    public void UpdateCore(ApplicationUser user, UpdateUserAccountCoreRequest request)
    {
        if (request.UserName != null)
        {
            var normalizedUserName = NormalizeUserName(request.UserName);
            user.UserName = normalizedUserName;
            user.NormalizedUserName = normalizedUserName.ToUpperInvariant();
        }

        if (request.Email != null)
        {
            var normalizedEmail = NormalizeEmail(request.Email);
            user.Email = normalizedEmail;
            user.NormalizedEmail = normalizedEmail?.ToUpperInvariant();
        }

        if (request.PhoneNumber != null)
        {
            user.PhoneNumber = NormalizePhoneNumber(request.PhoneNumber);
        }

        if (request.FirstName != null) user.FirstName = request.FirstName;
        if (request.LastName != null) user.LastName = request.LastName;
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        if (request.Status.HasValue) user.Status = request.Status.Value;
        if (request.AvatarId.HasValue) user.AvatarId = request.AvatarId.Value;

        user.ConcurrencyStamp = Guid.NewGuid().ToString();
    }

    public async Task ReplaceSingleRoleAsync(
        ApplicationUser user,
        ulong roleId,
        bool allowSuperAdministratorRoleAssignment = false,
        CancellationToken cancellationToken = default)
    {
        var currentUserRoles = await roleRepository.GetUserRolesAsync(
            predicate: x => x.UserId == user.Id,
            cancellationToken: cancellationToken);

        var alreadyHasTargetRole = currentUserRoles.Any(x => x.RoleId == roleId);
        if (alreadyHasTargetRole)
        {
            var redundantRoles = currentUserRoles
                .Where(x => x.RoleId != roleId)
                .ToList();

            if (redundantRoles.Count > 0)
            {
                roleRepository.RemoveUserRoleRange(redundantRoles);
            }

            user.SecurityStamp = Guid.NewGuid().ToString();
            return;
        }

        roleRepository.RemoveUserRoleRange(currentUserRoles);

        var newUserRoles = (await roleRepository.GetAllAsync(
                predicate: role =>
                    (allowSuperAdministratorRoleAssignment ||
                     role.Name != nameof(AppRoleEnum.SuperAdministrator)) &&
                    role.Id == roleId,
                cancellationToken: cancellationToken))
            .Select(role => new ApplicationUserRole
            {
                User = user,
                UserId = user.Id,
                Role = role,
                RoleId = role.Id
            })
            .ToList();

        if (newUserRoles.Count > 0)
        {
            roleRepository.AddUserRoleRange(newUserRoles);
        }

        user.SecurityStamp = Guid.NewGuid().ToString();
    }

    public void Deactivate(ApplicationUser user, ulong actorUserId, DateTime deletedAt, bool markAsDeleted = true)
    {
        user.IsActive = false;

        if (markAsDeleted)
        {
            user.DeletedAt = deletedAt;
            user.DeleterId = actorUserId;
        }

        user.ConcurrencyStamp = Guid.NewGuid().ToString();
    }
}
