using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;

namespace Application.Handlers.Users.Queries;

public class GetDtUsersQuery : DatatablesRequest, IRequest<AppResponse<DatatablesResponse<UserInfo>>>
{
    public required List<ulong> ExcludedUserIds { get; set; } = [];
    public required bool IgnoreDisabled { get; set; } = false;
}