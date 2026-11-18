using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectDetailsQuery, AppResponse<ProjectDetailResponse>>
{
    public async Task<AppResponse<ProjectDetailResponse>> Handle(
        GetProjectDetailsQuery request, CancellationToken cancellationToken)
    {
        var project = await projectRepository.FirstOrDefaultAsync<ProjectDetailResponse>(
            predicate: p => p.Id == request.Id, asNoTracking: true, cancellationToken: cancellationToken);

        return project == null
            ? AppResponse<ProjectDetailResponse>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<ProjectDetailResponse>.Success(project);
    }
}
