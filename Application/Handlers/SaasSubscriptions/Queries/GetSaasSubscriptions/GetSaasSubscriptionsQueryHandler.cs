using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptions;

public class GetSaasSubscriptionsQueryHandler(ISaasSubscriptionRepository repository)
    : IRequestHandler<GetSaasSubscriptionsQuery, AppResponse<List<SaasSubscriptionResponse>>>
{
    public async Task<AppResponse<List<SaasSubscriptionResponse>>> Handle(
        GetSaasSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var subscriptions = await repository.GetListForReportingAsync(
            x => (!request.Status.HasValue || x.Status == request.Status.Value) &&
                 (!request.PartnerId.HasValue || x.PartnerId == request.PartnerId.Value) &&
                 (!request.ProductId.HasValue ||
                  x.ProductId == request.ProductId.Value ||
                  (x.SaasCategory != null && x.SaasCategory.CategoryProducts.Any(cp => cp.ProductId == request.ProductId.Value))) &&
                 (!request.SaasCategoryId.HasValue || x.SaasCategoryId == request.SaasCategoryId.Value),
            cancellationToken);
        return AppResponse<List<SaasSubscriptionResponse>>.Success(subscriptions);
    }
}
