using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;

public class CreateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository,
    IProductRepository productRepository,
    ISaasCategoryRepository saasCategoryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasSubscriptionCommand, AppResponse<SaasSubscriptionResponse>>
{
    public Task<AppResponse<SaasSubscriptionResponse>> Handle(
        CreateSaasSubscriptionCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.ProductId is { } productId && !await productRepository.AnyAsync(x => x.Id == productId, ct))
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                category = await saasCategoryRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == saasCategoryId && x.IsActive,
                    asNoTracking: true,
                    cancellationToken: ct);
                if (category == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);
            }

            var subscription = new SaasSubscription { StartDate = request.StartDate };
            request.ApplyTo(subscription);
            subscription.ListPrice = category?.Price;
            if (!subscription.Mrr.HasValue && category?.Price is { } categoryPrice)
                subscription.Mrr = category.BillingCycle.ToMonthlyAmount(categoryPrice);

            repository.Add(subscription);
            await repository.SaveChangesAsync(ct);

            var response = subscription.Adapt<SaasSubscriptionResponse>();
            response.SaasCategoryCode = category?.Code;
            response.SaasCategoryName = category?.Name;
            response.SaasCategoryPrice = category?.Price;
            response.SaasCategoryBillingCycle = category?.BillingCycle;
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
