using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Queries.GetExecutiveAccountingDocuments;

public record GetExecutiveAccountingDocumentsQuery(int? Year = null)
    : IRequest<AppResponse<List<AccountingDocumentCategoryGroupResponse>>>;
