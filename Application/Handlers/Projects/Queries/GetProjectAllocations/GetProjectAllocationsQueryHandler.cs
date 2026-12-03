using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAllocations;

public class GetProjectAllocationsQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectAllocationsQuery, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(GetProjectAllocationsQuery request, CancellationToken cancellationToken) =>
        AppResponse<object>.Success((object)await reader.ReadAsync(ProjectDossierQueryKind.ALLOCATIONS,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
