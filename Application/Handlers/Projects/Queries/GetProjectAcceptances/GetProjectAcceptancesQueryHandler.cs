using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAcceptances;

public class GetProjectAcceptancesQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectAcceptancesQuery, AppResponse<PaginationResponse<ProjectAcceptanceResponse>>>
{
    public async Task<AppResponse<PaginationResponse<ProjectAcceptanceResponse>>> Handle(GetProjectAcceptancesQuery request, CancellationToken cancellationToken) =>
        AppResponse<PaginationResponse<ProjectAcceptanceResponse>>.Success((PaginationResponse<ProjectAcceptanceResponse>)await reader.ReadAsync(ProjectDossierQueryKind.ACCEPTANCES,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
