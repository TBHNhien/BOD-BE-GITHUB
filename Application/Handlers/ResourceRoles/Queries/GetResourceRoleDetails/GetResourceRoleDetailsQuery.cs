using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using MediatR;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoleDetails;

public record GetResourceRoleDetailsQuery(ulong Id)
    : IRequest<AppResponse<ResourceRoleResponse>>;
