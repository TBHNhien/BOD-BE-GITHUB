using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentDownloadUrl;

public record GetDocumentDownloadUrlQuery(ulong Id) : IRequest<AppResponse<DocumentDownloadUrlResponse>>;
