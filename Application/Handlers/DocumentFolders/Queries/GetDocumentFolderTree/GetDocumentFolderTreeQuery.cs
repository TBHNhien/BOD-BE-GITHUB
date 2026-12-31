using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolderTree;

public record GetDocumentFolderTreeQuery(bool? IsActive = null, DocumentLanguage? Language = null)
    : IRequest<AppResponse<List<DocumentFolderTreeNodeResponse>>>;
