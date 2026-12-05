using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.DeleteProjectDocument;

public class DeleteProjectDocumentCommand : ProjectDossierMutation, IRequest<AppResponse<ProjectDossierMutationResponse>>
{
    [System.Text.Json.Serialization.JsonIgnore] public ulong DocumentId { get; set; }
}
