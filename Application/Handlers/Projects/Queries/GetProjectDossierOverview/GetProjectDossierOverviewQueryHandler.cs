using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDossierOverview;

public class GetProjectDossierOverviewQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectDossierOverviewQuery, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(GetProjectDossierOverviewQuery request, CancellationToken cancellationToken) =>
        AppResponse<object>.Success((object)await reader.ReadAsync(ProjectDossierQueryKind.OVERVIEW,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
