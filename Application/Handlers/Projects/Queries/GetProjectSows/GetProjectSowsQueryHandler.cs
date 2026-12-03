using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSows;

public class GetProjectSowsQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectSowsQuery, AppResponse<PaginationResponse<ProjectSowResponse>>>
{
    public async Task<AppResponse<PaginationResponse<ProjectSowResponse>>> Handle(GetProjectSowsQuery request, CancellationToken cancellationToken) =>
        AppResponse<PaginationResponse<ProjectSowResponse>>.Success((PaginationResponse<ProjectSowResponse>)await reader.ReadAsync(ProjectDossierQueryKind.SOWS,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
