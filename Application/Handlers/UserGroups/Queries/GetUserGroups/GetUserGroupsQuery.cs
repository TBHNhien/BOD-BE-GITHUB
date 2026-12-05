using Application.Common.Models;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Base;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.UserGroups.Queries.GetUserGroups;

public class GetUserGroupsQuery : PaginationRequest, IRequest<AppResponse<IPaginate<GetUserGroupsResponse>>>
{
    public string? Keywords { get; set; }
    public bool? IsActive { get; set; }
    public List<ulong>? UserGroupIds { get; set; }
    public List<ulong>? ExcludedUserGroupIds { get; set; }
}

public class GetUserGroupsResponse : ModificationAuditedEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public IList<UserGroupMemberInfo> Members { get; set; } = [];
    public IList<UserGroupRoleInfo> GroupRoles { get; set; } = [];
}

public class UserGroupMemberInfo
{
    public ulong UserId { get; set; }
    public UserGroupMemberUserInfo? User { get; set; }
}

public class UserGroupMemberUserInfo
{
    public string UserName { get; set; } = string.Empty;
    public string? FullName { get; set; }
}

public class UserGroupRoleInfo
{
    public ulong RoleId { get; set; }
    public UserGroupRoleRoleInfo? Role { get; set; }
}

public class UserGroupRoleRoleInfo
{
    public string Name { get; set; } = string.Empty;
}

