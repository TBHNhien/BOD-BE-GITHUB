using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Commands.CommitDocumentUpload;

public class CommitDocumentUploadCommand : IRequest<AppResponse<DocumentResponse>>
{
    public ulong? DocumentId { get; set; }
    public string StorageKey { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong FolderId { get; set; }
    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Summary { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string FileName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public DocumentLanguage? Language { get; set; }
    public bool? AllowAiRead { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
