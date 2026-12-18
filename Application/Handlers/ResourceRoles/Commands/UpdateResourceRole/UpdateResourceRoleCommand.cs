using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.UpdateResourceRole;

public class UpdateResourceRoleCommand : ResourceRoleWriteRequest, IRequest<AppResponse<ResourceRoleResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
