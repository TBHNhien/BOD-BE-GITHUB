using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Projects.Commands.UploadProjectDocuments;

public class UploadProjectDocumentsCommand : IRequest<AppResponse<ProjectDocumentUploadResponse>>
{
    [JsonIgnore] public ulong ProjectId { get; set; }
    public Guid OperationId { get; set; }
    public long ExpectedProjectRevision { get; set; }
    public IFormFileCollection Files { get; set; } = new FormFileCollection();
}
public record ProjectDocumentUploadResponse(long ProjectRevision, List<ProjectDocumentFileResponse> Files);
