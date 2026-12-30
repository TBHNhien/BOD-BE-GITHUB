using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.InitDocumentUpload;

public class InitDocumentUploadCommand : IRequest<AppResponse<InitDocumentUploadResponse>>
{
    public ulong FolderId { get; set; }
    public string FileName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public long FileSize { get; set; }
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public ulong? DocumentId { get; set; }
}
