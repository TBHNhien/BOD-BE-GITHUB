using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Base;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.UserGroups.Queries.GetUserGroupDetails;

public class GetUserGroupDetailsQuery : IRequest<AppResponse<GetUserGroupDetailsResponse>>
{
    public ulong Id { get; set; }
}

public class GetUserGroupDetailsResponse : ModificationAuditedEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public IList<UserGroupMemberDetailInfo> Members { get; set; } = [];
    public IList<UserGroupRoleDetailInfo> GroupRoles { get; set; } = [];
}

public class UserGroupMemberDetailInfo
{
    public ulong UserId { get; set; }
    public UserGroupMemberDetailUserInfo? User { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
}

public class UserGroupMemberDetailUserInfo
{
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
}

public class UserGroupRoleDetailInfo
{
    public ulong RoleId { get; set; }
    public UserGroupRoleDetailRoleInfo? Role { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? CreatorId { get; set; }
}

public class UserGroupRoleDetailRoleInfo
{
    public string Name { get; set; } = string.Empty;
}

