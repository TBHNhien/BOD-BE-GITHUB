using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.SaveProjectDocument;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class SaveProjectDocumentCommand : ProjectDocumentRequest, IRequest<AppResponse<ProjectDossierMutationResponse>>
{
    [System.Text.Json.Serialization.JsonIgnore] public ulong? DocumentId { get; set; }
}
