using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptionsPaged;

public class GetSaasSubscriptionsPagedQueryHandler(ISaasSubscriptionRepository repository)
    : IRequestHandler<GetSaasSubscriptionsPagedQuery, AppResponse<IPaginate<SaasSubscriptionResponse>>>
{
    public async Task<AppResponse<IPaginate<SaasSubscriptionResponse>>> Handle(
        GetSaasSubscriptionsPagedQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<SaasSubscription>(
            request.Search, x => x.CustomerName, x => x.ProductName, x => x.Notes);

        var predicate = search.AndAlso(x =>
            (!request.Status.HasValue || x.Status == request.Status.Value) &&
            (!request.PartnerId.HasValue || x.PartnerId == request.PartnerId.Value) &&
            (!request.ProductId.HasValue || x.ProductId == request.ProductId.Value) &&
            (!request.SaasCategoryId.HasValue || x.SaasCategoryId == request.SaasCategoryId.Value));

        var result = await repository.GetPagedForReportingAsync(
            predicate, request.Page, request.PageSize, cancellationToken);

        return AppResponse<IPaginate<SaasSubscriptionResponse>>.Success(result);
    }
}
