using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenses;

public class GetCompanyExpensesQueryHandler(ICompanyExpenseRepository repository)
    : IRequestHandler<GetCompanyExpensesQuery, AppResponse<IPaginate<CompanyExpenseResponse>>>
{
    public async Task<AppResponse<IPaginate<CompanyExpenseResponse>>> Handle(
        GetCompanyExpensesQuery request, CancellationToken cancellationToken)
    {
        var expenses = await repository.GetPagingListAsync<CompanyExpenseResponse>(
            predicate: request.Filter.GetPredicate(),
            orderBy: query => Sort(query, request.SortBy, request.SortDir == "asc").ThenBy(x => x.Id),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        return AppResponse<IPaginate<CompanyExpenseResponse>>.Success(expenses);
    }

    private static IOrderedQueryable<CompanyExpense> Sort(
        IQueryable<CompanyExpense> query, string sortBy, bool ascending) => (sortBy, ascending) switch
    {
        ("amount", true) => query.OrderBy(x => x.Amount == null).ThenBy(x => x.Amount),
        ("amount", false) => query.OrderBy(x => x.Amount == null).ThenByDescending(x => x.Amount),
        ("category", true) => query.OrderBy(x => x.Category),
        ("category", false) => query.OrderByDescending(x => x.Category),
        (_, true) => query.OrderBy(x => x.PeriodStart),
        _ => query.OrderByDescending(x => x.PeriodStart)
    };
}
