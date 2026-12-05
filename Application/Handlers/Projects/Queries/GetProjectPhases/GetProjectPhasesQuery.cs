using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhases;

public class GetProjectPhasesQuery : IRequest<AppResponse<List<ProjectPhaseResponse>>>
{
    public ulong ProjectId { get; set; }
}
