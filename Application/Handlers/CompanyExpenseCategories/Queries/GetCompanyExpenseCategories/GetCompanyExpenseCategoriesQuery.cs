using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategories;

public record GetCompanyExpenseCategoriesQuery(string? Q = null, bool? IsActive = null)
    : IRequest<AppResponse<List<CompanyExpenseCategoryResponse>>>;
