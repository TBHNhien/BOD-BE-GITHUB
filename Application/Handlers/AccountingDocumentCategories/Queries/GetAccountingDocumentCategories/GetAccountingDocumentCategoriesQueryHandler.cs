using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.AccountingDocumentCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Queries.GetAccountingDocumentCategories;

public class GetAccountingDocumentCategoriesQueryHandler(IAccountingDocumentCategoryRepository repository)
    : IRequestHandler<GetAccountingDocumentCategoriesQuery, AppResponse<List<AccountingDocumentCategoryResponse>>>
{
    public async Task<AppResponse<List<AccountingDocumentCategoryResponse>>> Handle(
        GetAccountingDocumentCategoriesQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<AccountingDocumentCategory>(
            request.Q?.Trim(), x => x.Code, x => x.Name);

        var categories = await repository.GetAllAsync<AccountingDocumentCategoryResponse>(
            predicate: search.AndAlso(x => !request.IsActive.HasValue || x.IsActive == request.IsActive.Value),
            orderBy: q => q.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ThenBy(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<List<AccountingDocumentCategoryResponse>>.Success(categories);
    }
}
