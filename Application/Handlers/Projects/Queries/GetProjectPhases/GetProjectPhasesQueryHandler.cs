using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhases;

public class GetProjectPhasesQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetProjectPhasesQuery, AppResponse<List<ProjectPhaseResponse>>>
{
    public async Task<AppResponse<List<ProjectPhaseResponse>>> Handle(GetProjectPhasesQuery request, CancellationToken cancellationToken)
    {
        if (!await projects.AnyAsync(p => p.Id == request.ProjectId, cancellationToken))
            return AppResponse<List<ProjectPhaseResponse>>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
        return AppResponse<List<ProjectPhaseResponse>>.Success(await projects.GetPhasesAsync(request.ProjectId, cancellationToken));
    }
}
