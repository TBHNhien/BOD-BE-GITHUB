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
        var subscriptions = await repository.GetAllAsync<SaasSubscriptionResponse>(
            predicate: x => (!request.Status.HasValue || x.Status == request.Status.Value) &&
                            (!request.ProductId.HasValue || x.ProductId == request.ProductId.Value),
            orderBy: q => q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
        return AppResponse<List<SaasSubscriptionResponse>>.Success(subscriptions);
    }
}
