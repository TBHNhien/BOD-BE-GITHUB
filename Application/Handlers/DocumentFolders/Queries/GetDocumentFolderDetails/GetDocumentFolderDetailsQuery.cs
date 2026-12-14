using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using MediatR;

namespace Application.Handlers.DocumentFolders.Queries.GetDocumentFolderDetails;

public record GetDocumentFolderDetailsQuery(ulong Id) : IRequest<AppResponse<DocumentFolderResponse>>;
