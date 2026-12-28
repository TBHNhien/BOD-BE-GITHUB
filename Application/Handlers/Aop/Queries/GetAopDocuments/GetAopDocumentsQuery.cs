using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopDocuments;

public sealed record GetAopDocumentsQuery(int Year, int? Month)
    : IRequest<AppResponse<List<AopDocumentDto>>>;
