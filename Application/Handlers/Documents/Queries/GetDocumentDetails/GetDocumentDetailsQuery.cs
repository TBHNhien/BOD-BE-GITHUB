using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using MediatR;

namespace Application.Handlers.Documents.Queries.GetDocumentDetails;

public record GetDocumentDetailsQuery(ulong Id) : IRequest<AppResponse<DocumentResponse>>;
