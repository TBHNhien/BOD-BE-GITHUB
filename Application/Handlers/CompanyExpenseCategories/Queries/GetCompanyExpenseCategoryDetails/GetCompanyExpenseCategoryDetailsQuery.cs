using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategoryDetails;

public record GetCompanyExpenseCategoryDetailsQuery(ulong Id) : IRequest<AppResponse<CompanyExpenseCategoryResponse>>;
