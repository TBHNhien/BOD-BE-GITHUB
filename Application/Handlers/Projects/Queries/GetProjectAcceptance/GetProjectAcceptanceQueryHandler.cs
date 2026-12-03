using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAcceptance;

public class GetProjectAcceptanceQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectAcceptanceQuery, AppResponse<ProjectAcceptanceResponse>>
{
    public async Task<AppResponse<ProjectAcceptanceResponse>> Handle(GetProjectAcceptanceQuery request, CancellationToken cancellationToken) =>
        AppResponse<ProjectAcceptanceResponse>.Success((ProjectAcceptanceResponse)await reader.ReadAsync(ProjectDossierQueryKind.ACCEPTANCE,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
