using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSow;

public class GetProjectSowQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectSowQuery, AppResponse<ProjectSowResponse>>
{
    public async Task<AppResponse<ProjectSowResponse>> Handle(GetProjectSowQuery request, CancellationToken cancellationToken) =>
        AppResponse<ProjectSowResponse>.Success((ProjectSowResponse)await reader.ReadAsync(ProjectDossierQueryKind.SOW,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
