using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectResources;

public class UpdateProjectResourcesCommand : ProjectResourcesRequest, IRequest<AppResponse<object>>
{
    [JsonIgnore]
    public ulong ProjectId { get; set; }

    public string? Reason { get; set; }
}
