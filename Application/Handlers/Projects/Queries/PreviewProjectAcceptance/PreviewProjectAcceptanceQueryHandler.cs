using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.PreviewProjectAcceptance;

public class PreviewProjectAcceptanceQueryHandler(ProjectDossierService service) : IRequestHandler<PreviewProjectAcceptanceQuery, AppResponse<ProjectDossierPreviewResponse>>
{
    public async Task<AppResponse<ProjectDossierPreviewResponse>> Handle(PreviewProjectAcceptanceQuery r, CancellationToken ct) =>
        AppResponse<ProjectDossierPreviewResponse>.Success(await service.PreviewAcceptanceAsync(r, ct));
}
