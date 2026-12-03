using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSowVersion;

public class GetProjectSowVersionQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectSowVersionQuery, AppResponse<ProjectSowVersionResponse>>
{
    public async Task<AppResponse<ProjectSowVersionResponse>> Handle(GetProjectSowVersionQuery request, CancellationToken cancellationToken) =>
        AppResponse<ProjectSowVersionResponse>.Success((ProjectSowVersionResponse)await reader.ReadAsync(ProjectDossierQueryKind.SOW_VERSION,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
