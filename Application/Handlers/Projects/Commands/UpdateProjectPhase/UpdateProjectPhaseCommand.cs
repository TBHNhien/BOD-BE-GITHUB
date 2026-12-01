using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectPhase;

public class UpdateProjectPhaseCommand : ProjectPhaseRequest, IRequest<AppResponse<ProjectPhaseResponse>>
{
    [JsonIgnore]
    public ulong ProjectId { get; set; }

    [JsonIgnore]
    public ulong PhaseId { get; set; }
}
