using Application.Common.Models;
using Application.Handlers.Users.DTOs;
using MediatR;

namespace Application.Handlers.Users.Queries.GetUserAiPermissions;

public sealed record GetUserAiPermissionsQuery(ulong UserId)
    : IRequest<AppResponse<UserAiPermissionsResponse>>;
