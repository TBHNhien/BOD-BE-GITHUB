using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhase;

public class GetProjectPhaseQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetProjectPhaseQuery, AppResponse<ProjectPhaseResponse>>
{
    public async Task<AppResponse<ProjectPhaseResponse>> Handle(GetProjectPhaseQuery request, CancellationToken cancellationToken)
    {
        var phase = await projects.GetPhaseResponseAsync(request.ProjectId, request.PhaseId, cancellationToken);
        return phase == null
            ? AppResponse<ProjectPhaseResponse>.Fail(MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<ProjectPhaseResponse>.Success(phase);
    }
}
