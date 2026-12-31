using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Documents.Commands.UpdateDocument;

public class UpdateDocumentCommand : IRequest<AppResponse<DocumentResponse>>
{
    public ulong Id { get; set; }
    public ulong FolderId { get; set; }
    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Summary { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public DocumentLanguage? Language { get; set; }
    public bool? AllowAiRead { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public IFormFile? File { get; set; }
}
