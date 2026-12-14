using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolderTree;

public record GetDocumentFolderTreeQuery(bool? IsActive = null)
    : IRequest<AppResponse<List<DocumentFolderTreeNodeResponse>>>;
