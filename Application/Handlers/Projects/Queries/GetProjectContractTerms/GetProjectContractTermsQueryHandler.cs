using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectContractTerms;

public class GetProjectContractTermsQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectContractTermsQuery, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(GetProjectContractTermsQuery request, CancellationToken cancellationToken) =>
        AppResponse<object>.Success((object)await reader.ReadAsync(ProjectDossierQueryKind.TERMS,
            request.ProjectId, request.DocumentId, request.VersionId, request, request.AsOfDate, cancellationToken));
}
