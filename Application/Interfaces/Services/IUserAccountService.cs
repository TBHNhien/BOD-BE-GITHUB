using Domain.Entities.System;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IUserAccountService
{
    string NormalizeUserName(string userName);

    string? NormalizeEmail(string? email);

    string? NormalizePhoneNumber(string? phoneNumber);

    Task<UserAccountConflictType> GetConflictTypeAsync(
        ulong? excludedUserId,
        string? normalizedUserName,
        string? normalizedEmail,
        string? normalizedPhoneNumber,
        CancellationToken cancellationToken = default);

    Task<ApplicationUser> CreateAsync(
        CreateUserAccountRequest request,
        CancellationToken cancellationToken = default);

    void UpdateCore(ApplicationUser user, UpdateUserAccountCoreRequest request);

    Task ReplaceSingleRoleAsync(
        ApplicationUser user,
        ulong roleId,
        bool allowSuperAdministratorRoleAssignment = false,
        CancellationToken cancellationToken = default);

    void Deactivate(ApplicationUser user, ulong actorUserId, DateTime deletedAt, bool markAsDeleted = true);
}

public enum UserAccountConflictType
{
    None = 0,
    UserName = 1,
    Email = 2,
    PhoneNumber = 3
}

public sealed class CreateUserAccountRequest
{
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public SalutationEnum? Salutation { get; init; }
    public string? Password { get; init; }
    public UserStatusEnum Status { get; init; } = UserStatusEnum.Verified;
    public bool IsActive { get; init; } = true;
    public ulong? AvatarId { get; init; }
    public ulong? RoleId { get; init; }
    public bool AllowSuperAdministratorRoleAssignment { get; init; }
}

public sealed class UpdateUserAccountCoreRequest
{
    public string? UserName { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public bool? IsActive { get; init; }
    public UserStatusEnum? Status { get; init; }
    public ulong? AvatarId { get; init; }
}
