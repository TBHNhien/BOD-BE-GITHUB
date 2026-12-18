using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseMilestones;

public record GetProjectPhaseMilestonesQuery(ulong ProjectId, ulong PhaseId)
    : IRequest<AppResponse<ProjectMilestonesResponse>>;
