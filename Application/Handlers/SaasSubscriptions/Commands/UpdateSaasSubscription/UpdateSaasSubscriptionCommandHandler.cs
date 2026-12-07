using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;

public class UpdateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository,
    IProductRepository productRepository,
    ISaasCategoryRepository saasCategoryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasSubscriptionCommand, AppResponse<SaasSubscriptionResponse>>
{
    public Task<AppResponse<SaasSubscriptionResponse>> Handle(
        UpdateSaasSubscriptionCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var subscription = await repository.GetForUpdateAsync(request.Id, ct);
            if (subscription == null)
                return AppResponse<SaasSubscriptionResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            // A subscription may keep the link to a product that was deleted after it was entered.
            if (request.ProductId is { } productId && productId != subscription.ProductId &&
                !await productRepository.AnyAsync(x => x.Id == productId, ct))
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

            var categoryChanged = request.SaasCategoryId != subscription.SaasCategoryId;
            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                if (categoryChanged)
                {
                    category = await saasCategoryRepository.FirstOrDefaultAsync(
                        predicate: x => x.Id == saasCategoryId && x.IsActive,
                        asNoTracking: true,
                        cancellationToken: ct);
                    if (category == null)
                        return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);
                }
                else
                {
                    // Keep the existing category link even if the category was later deactivated or soft-deleted.
                    category = await saasCategoryRepository.GetByIdIncludingDeletedAsync(saasCategoryId, ct);
                }
            }

            request.ApplyTo(subscription);
            if (categoryChanged)
            {
                subscription.ListPrice = category?.Price;
                if (!subscription.Mrr.HasValue && category?.Price is { } categoryPrice)
                    subscription.Mrr = category.BillingCycle.ToMonthlyAmount(categoryPrice);
            }

            await repository.SaveChangesAsync(ct);

            var response = subscription.Adapt<SaasSubscriptionResponse>();
            response.SaasCategoryCode = category?.Code;
            response.SaasCategoryName = category?.Name;
            response.SaasCategoryPrice = category?.Price;
            response.SaasCategoryBillingCycle = category?.BillingCycle;
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
