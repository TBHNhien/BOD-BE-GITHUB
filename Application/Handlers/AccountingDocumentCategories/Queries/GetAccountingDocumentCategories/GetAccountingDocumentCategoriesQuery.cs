using Application.Common.Models;
using Application.Handlers.AccountingDocumentCategories.DTOs;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Queries.GetAccountingDocumentCategories;

public record GetAccountingDocumentCategoriesQuery(string? Q = null, bool? IsActive = null)
    : IRequest<AppResponse<List<AccountingDocumentCategoryResponse>>>;
