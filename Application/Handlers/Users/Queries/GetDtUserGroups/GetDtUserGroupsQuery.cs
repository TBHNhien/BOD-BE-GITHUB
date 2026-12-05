using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Users.Queries;

public class GetDtUserGroupsQuery : DatatablesRequest, IRequest<AppResponse<DatatablesResponse<UserGroup>>>
{
    public required List<ulong> ExcludedUserGroupIds { get; set; } = [];
    public required bool IgnoreDisabled { get; set; } = false;
}