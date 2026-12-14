using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;

public class UpdateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository,
    IPartnerRepository partnerRepository,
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

            var partnerId = request.PartnerId!.Value;
            if (subscription.ProjectId.HasValue && partnerId != subscription.PartnerId)
                return AppResponse<SaasSubscriptionResponse>.Fail(
                    MessageConstants.Project.UnlinkSaasSubscriptionsBeforeCustomerChange, statusCode: HttpStatusCode.Conflict);

            Partner? partner;
            if (partnerId != subscription.PartnerId)
            {
                partner = await partnerRepository.GetForUpdateAsync(partnerId, ct);
                if (partner == null || !partner.IsCustomer)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);
            }
            else
            {
                partner = await repository.GetPartnerByIdIncludingDeletedAsync(partnerId, ct);
                if (partner == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);
            }

            var productId = request.ProductId!.Value;
            Product? product;
            if (productId != subscription.ProductId)
            {
                product = await productRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == productId,
                    asNoTracking: true,
                    cancellationToken: ct);
            }
            else
            {
                product = await repository.GetProductByIdIncludingDeletedAsync(productId, ct);
            }

            if (product == null)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

            var categoryChanged = request.SaasCategoryId != subscription.SaasCategoryId;
            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                if (categoryChanged)
                {
                    category = await saasCategoryRepository.GetActiveByIdAsync(saasCategoryId, ct);
                    if (category == null)
                        return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);
                }
                else
                {
                    category = await saasCategoryRepository.GetByIdIncludingDeletedAsync(saasCategoryId, ct);
                }

                if (category == null || category.ProductId != product.Id)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "Selected SaaS package does not belong to the selected product.");
            }

            var existingBillingCycle = subscription.BillingCycle;
            request.ApplyTo(subscription);
            subscription.PartnerId = partner.Id;
            subscription.CustomerName = partner.Name;
            subscription.ProductId = product.Id;
            subscription.ProductName = product.Name;
            subscription.BillingCycle = request.BillingCycle ??
                (categoryChanged ? category?.BillingCycle : existingBillingCycle ?? category?.BillingCycle);

            if (categoryChanged)
            {
                subscription.ListPrice = category?.Price;
                if (!subscription.Mrr.HasValue && category?.Price is { } categoryPrice)
                    subscription.Mrr = (subscription.BillingCycle ?? category.BillingCycle).ToMonthlyAmount(categoryPrice);
            }

            if (subscription.Status == SaasSubscriptionStatus.RENEWED && !subscription.RenewedAt.HasValue)
                subscription.RenewedAt = subscription.EndDate;

            await repository.SaveChangesAsync(ct);

            var response = SaasSubscriptionResponse.FromEntity(subscription, partner, product, category);
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
