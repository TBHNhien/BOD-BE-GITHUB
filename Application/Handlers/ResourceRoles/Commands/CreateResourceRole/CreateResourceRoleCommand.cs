using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.CreateResourceRole;

public class CreateResourceRoleCommand : ResourceRoleWriteRequest, IRequest<AppResponse<ResourceRoleResponse>>;
