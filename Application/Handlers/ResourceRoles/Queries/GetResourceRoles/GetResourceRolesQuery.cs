using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using MediatR;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoles;

public record GetResourceRolesQuery(string? Q = null, bool? IsActive = null)
    : IRequest<AppResponse<List<ResourceRoleResponse>>>;
