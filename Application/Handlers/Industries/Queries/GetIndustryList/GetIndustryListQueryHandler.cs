using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustryList;

public class GetIndustryListQueryHandler(IIndustryRepository industryRepository)
    : IRequestHandler<GetIndustryListQuery, AppResponse<IPaginate<IndustryResponse>>>
{
    public async Task<AppResponse<IPaginate<IndustryResponse>>> Handle(
        GetIndustryListQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Industry>(request.Q, x => x.Code, x => x.Name);
        var industries = await industryRepository.GetPagingListAsync<IndustryResponse>(
            predicate: search.AndAlso(x => !request.IsActive.HasValue || x.IsActive == request.IsActive.Value),
            orderBy: query => query.OrderBy(x => x.Name).ThenBy(x => x.Id),
            page: request.Page, size: request.PageSize, cancellationToken: cancellationToken);
        return AppResponse<IPaginate<IndustryResponse>>.Success(industries);
    }
}
