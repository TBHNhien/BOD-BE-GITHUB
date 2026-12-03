using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Projects.Commands.DeleteProjectPhase;

public class DeleteProjectPhaseCommand : IRequest<AppResponse>
{
    public long ExpectedProjectRevision { get; set; }
    [JsonIgnore]
    public ulong ProjectId { get; set; }

    [JsonIgnore]
    public ulong PhaseId { get; set; }
}
