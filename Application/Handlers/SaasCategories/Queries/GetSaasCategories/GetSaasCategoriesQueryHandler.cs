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
        var categories = await repository.GetAllAsync<SaasCategoryResponse>(
            predicate: search.AndAlso(x => !request.IsActive.HasValue || x.IsActive == request.IsActive.Value),
            orderBy: q => q.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ThenBy(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
        return AppResponse<List<SaasCategoryResponse>>.Success(categories);
    }
}
