using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhase;

public class GetProjectPhaseQuery : IRequest<AppResponse<ProjectPhaseResponse>>
{
    public ulong ProjectId { get; set; }
    public ulong PhaseId { get; set; }
}
