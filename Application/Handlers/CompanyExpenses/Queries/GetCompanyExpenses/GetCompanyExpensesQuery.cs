using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenses;

public class GetCompanyExpensesQuery : PaginationRequest, IRequest<AppResponse<IPaginate<CompanyExpenseResponse>>>
{
    public CompanyExpenseFilter Filter { get; init; } = new();
    public string SortBy { get; init => field = value.Trim().ToLowerInvariant(); } = "periodstart";
    public string SortDir { get; init => field = value.Trim().ToLowerInvariant(); } = "desc";
}
