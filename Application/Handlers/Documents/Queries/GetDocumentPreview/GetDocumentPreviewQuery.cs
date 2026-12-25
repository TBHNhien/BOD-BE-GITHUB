using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentPreview;

public record GetDocumentPreviewQuery(ulong Id) : IRequest<AppResponse<DocumentPreviewResponse>>;
