using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseMilestones;

public class GetProjectPhaseMilestonesQueryHandler(IProjectDossierRepository repository)
    : IRequestHandler<GetProjectPhaseMilestonesQuery, AppResponse<ProjectMilestonesResponse>>
{
    public async Task<AppResponse<ProjectMilestonesResponse>> Handle(GetProjectPhaseMilestonesQuery request, CancellationToken ct)
    {
        var phase = await repository.LoadPhaseTimelineAsync(request.ProjectId, request.PhaseId, ct);
        return phase is null
            ? AppResponse<ProjectMilestonesResponse>.Fail(MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<ProjectMilestonesResponse>.Success(ProjectMilestonesResponse.From(phase, phase.Project.Revision));
    }
}
