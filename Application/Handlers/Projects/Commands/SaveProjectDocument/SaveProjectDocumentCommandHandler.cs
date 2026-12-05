using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;
namespace Application.Handlers.Projects.Commands.SaveProjectDocument;

public class SaveProjectDocumentCommandHandler(ProjectDossierService service) : IRequestHandler<SaveProjectDocumentCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(SaveProjectDocumentCommand r, CancellationToken ct) => AppResponse<ProjectDossierMutationResponse>.Success(await service.SaveDocumentAsync(r, r.DocumentId, ct));
}
