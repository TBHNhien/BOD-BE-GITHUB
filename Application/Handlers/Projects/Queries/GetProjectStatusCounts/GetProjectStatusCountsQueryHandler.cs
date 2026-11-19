using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectStatusCounts;

public class GetProjectStatusCountsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectStatusCountsQuery, AppResponse<ProjectStatusCountsResponse>>
{
    public async Task<AppResponse<ProjectStatusCountsResponse>> Handle(
        GetProjectStatusCountsQuery request, CancellationToken cancellationToken)
    {
        var counts = await projectRepository.CountByStatusAsync(request.ToPredicate(), cancellationToken);
        return AppResponse<ProjectStatusCountsResponse>.Success(new ProjectStatusCountsResponse(
            counts.GetValueOrDefault(nameof(ProjectStatus.PLANNED)),
            counts.GetValueOrDefault(nameof(ProjectStatus.IN_PROGRESS)),
            counts.GetValueOrDefault(nameof(ProjectStatus.ON_HOLD)),
            counts.GetValueOrDefault(nameof(ProjectStatus.ACCEPTED)),
            counts.GetValueOrDefault(nameof(ProjectStatus.CANCELLED))));
    }
}
