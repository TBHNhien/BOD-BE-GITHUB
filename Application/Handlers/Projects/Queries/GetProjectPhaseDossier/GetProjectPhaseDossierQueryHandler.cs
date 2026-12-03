using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseDossier;

public class GetProjectPhaseDossierQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectPhaseDossierQuery, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(GetProjectPhaseDossierQuery request, CancellationToken cancellationToken) =>
        AppResponse<object>.Success((object)await reader.ReadAsync(ProjectDossierQueryKind.PHASE,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
