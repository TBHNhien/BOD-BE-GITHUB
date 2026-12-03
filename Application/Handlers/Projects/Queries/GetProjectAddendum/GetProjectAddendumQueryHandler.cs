using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAddendum;

public class GetProjectAddendumQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectAddendumQuery, AppResponse<ProjectAddendumResponse>>
{
    public async Task<AppResponse<ProjectAddendumResponse>> Handle(GetProjectAddendumQuery request, CancellationToken cancellationToken) =>
        AppResponse<ProjectAddendumResponse>.Success((ProjectAddendumResponse)await reader.ReadAsync(ProjectDossierQueryKind.ADDENDUM,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
