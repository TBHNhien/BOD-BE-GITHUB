using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAddenda;

public class GetProjectAddendaQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectAddendaQuery, AppResponse<PaginationResponse<ProjectAddendumResponse>>>
{
    public async Task<AppResponse<PaginationResponse<ProjectAddendumResponse>>> Handle(GetProjectAddendaQuery request, CancellationToken cancellationToken) =>
        AppResponse<PaginationResponse<ProjectAddendumResponse>>.Success((PaginationResponse<ProjectAddendumResponse>)await reader.ReadAsync(ProjectDossierQueryKind.ADDENDA,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
