using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.PreviewProjectAddendum;

public class PreviewProjectAddendumQueryHandler(ProjectDossierService service) : IRequestHandler<PreviewProjectAddendumQuery, AppResponse<ProjectDossierPreviewResponse>>
{
    public async Task<AppResponse<ProjectDossierPreviewResponse>> Handle(PreviewProjectAddendumQuery r, CancellationToken ct) =>
        AppResponse<ProjectDossierPreviewResponse>.Success(await service.PreviewAddendumAsync(r, ct));
}
