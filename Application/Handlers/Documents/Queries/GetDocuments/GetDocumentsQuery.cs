using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocuments;

public class GetDocumentsQuery : IRequest<AppResponse<IPaginate<DocumentResponse>>>
{
    public ulong? FolderId { get; set; }
    public bool IncludeSubFolders { get; set; } = true;
    public string? Q { get; set; }
    public string? FileType { get; set; }
    public DocumentAccessLevel? AccessLevel { get; set; }
    public DocumentLanguage? Language { get; set; }
    public bool? AllowAiRead { get; set; }
    public DocumentSource? Source { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
    public string SortBy { get; set; } = "updatedAt";
    public string SortDir { get; set; } = "desc";
}
