using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolders;

public record GetDocumentFoldersQuery(
    string? Q = null,
    bool? IsActive = null,
    ulong? ParentId = null,
    DocumentAccessLevel? AccessLevel = null,
    DocumentSource? Source = null)
    : IRequest<AppResponse<List<DocumentFolderResponse>>>;
