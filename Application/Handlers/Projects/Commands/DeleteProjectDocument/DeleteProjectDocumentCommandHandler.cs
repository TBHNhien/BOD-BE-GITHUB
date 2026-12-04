using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;
namespace Application.Handlers.Projects.Commands.DeleteProjectDocument;

public class DeleteProjectDocumentCommandHandler(ProjectDossierService service) : IRequestHandler<DeleteProjectDocumentCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(DeleteProjectDocumentCommand r, CancellationToken ct) => AppResponse<ProjectDossierMutationResponse>.Success(await service.DeleteDocumentAsync(r, r.DocumentId, ct));
}
