using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategories;

public class GetCompanyExpenseCategoriesQueryHandler(ICompanyExpenseCategoryRepository repository)
    : IRequestHandler<GetCompanyExpenseCategoriesQuery, AppResponse<List<CompanyExpenseCategoryResponse>>>
{
    public async Task<AppResponse<List<CompanyExpenseCategoryResponse>>> Handle(
        GetCompanyExpenseCategoriesQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<CompanyExpenseCategory>(request.Q?.Trim(), x => x.Code, x => x.Name);
        var categories = await repository.GetAllAsync<CompanyExpenseCategoryResponse>(
            predicate: search.AndAlso(x => !request.IsActive.HasValue || x.IsActive == request.IsActive.Value),
            orderBy: q => q.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ThenBy(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
        return AppResponse<List<CompanyExpenseCategoryResponse>>.Success(categories);
    }
}
