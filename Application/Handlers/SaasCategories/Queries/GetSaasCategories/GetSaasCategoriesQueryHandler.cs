using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategories;

public class GetSaasCategoriesQueryHandler(ISaasCategoryRepository repository)
    : IRequestHandler<GetSaasCategoriesQuery, AppResponse<List<SaasCategoryResponse>>>
{
    public async Task<AppResponse<List<SaasCategoryResponse>>> Handle(
        GetSaasCategoriesQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<SaasCategory>(
            request.Q?.Trim(), x => x.Code, x => x.Name, x => x.Description);

        var predicate = search.AndAlso(x =>
            (!request.IsActive.HasValue || x.IsActive == request.IsActive.Value) &&
            (!request.ProductId.HasValue || x.CategoryProducts.Any(cp => cp.ProductId == request.ProductId.Value)) &&
            (!request.IsCombo.HasValue || (request.IsCombo.Value ? x.CategoryProducts.Count > 1 : x.CategoryProducts.Count <= 1)));

        var categories = await repository.GetListForReportingAsync(predicate, cancellationToken);
        return AppResponse<List<SaasCategoryResponse>>.Success(categories);
    }
}
