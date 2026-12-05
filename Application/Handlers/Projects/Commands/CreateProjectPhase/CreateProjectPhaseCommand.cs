using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectPhase;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class CreateProjectPhaseCommand : ProjectPhaseRequest, IRequest<AppResponse<ProjectPhaseResponse>>
{
    [JsonIgnore]
    public ulong ProjectId { get; set; }
}
