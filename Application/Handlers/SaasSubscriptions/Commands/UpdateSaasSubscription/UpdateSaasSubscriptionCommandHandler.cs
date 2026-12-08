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
            Partner? partner;
            if (partnerId != subscription.PartnerId)
            {
                partner = await partnerRepository.GetForUpdateAsync(partnerId, ct);
                if (partner == null || !partner.IsCustomer)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);
            }
            else
            {
                // Keep existing partner link even if the partner was later soft-deleted or updated.
                partner = await repository.GetPartnerByIdIncludingDeletedAsync(partnerId, ct);
                if (partner == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);
            }

            var categoryChanged = request.SaasCategoryId != subscription.SaasCategoryId;
            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                if (categoryChanged)
                {
                    category = await saasCategoryRepository.GetActiveWithProductsAsync(saasCategoryId, ct);
                    if (category == null)
                        return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);
                }
                else
                {
                    // Keep the existing category link even if the category was later deactivated or soft-deleted.
                    category = await saasCategoryRepository.GetByIdIncludingDeletedAsync(saasCategoryId, ct);
                }
            }

            Product? resolvedProduct = null;
            ulong? resolvedProductId;
            string resolvedProductName;

            if (category is { CategoryProducts.Count: 1 })
            {
                var linkedProduct = category.CategoryProducts[0].Product;
                if (request.ProductId.HasValue && request.ProductId.Value != linkedProduct.Id)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "Selected productId does not match the product linked to this SaaS category.");

                resolvedProduct = linkedProduct;
                resolvedProductId = linkedProduct.Id;
                resolvedProductName = linkedProduct.Name;
            }
            else if (category is { CategoryProducts.Count: > 1 })
            {
                if (request.ProductId.HasValue)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "Do not specify productId when selecting a combo SaaS category.");

                resolvedProductId = null;
                resolvedProductName = string.IsNullOrWhiteSpace(request.ProductName)
                    ? category.Name
                    : request.ProductName;
            }
            else
            {
                if (!request.ProductId.HasValue)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "productId is required when no product-linked SaaS category is selected.");

                var requestedProductId = request.ProductId.Value;
                if (requestedProductId != subscription.ProductId)
                {
                    resolvedProduct = await productRepository.FirstOrDefaultAsync(
                        predicate: x => x.Id == requestedProductId,
                        asNoTracking: true,
                        cancellationToken: ct);
                }
                else
                {
                    // A subscription may keep the link to a product that was deleted after it was entered.
                    resolvedProduct = await repository.GetProductByIdIncludingDeletedAsync(requestedProductId, ct);
                }

                if (resolvedProduct == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

                resolvedProductId = resolvedProduct.Id;
                resolvedProductName = resolvedProduct.Name;
            }

            var existingBillingCycle = subscription.BillingCycle;
            request.ApplyTo(subscription);
            subscription.PartnerId = partner.Id;
            subscription.CustomerName = partner.Name;
            subscription.ProductId = resolvedProductId;
            subscription.ProductName = resolvedProductName;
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

            var response = SaasSubscriptionResponse.FromEntity(subscription, partner, resolvedProduct, category);
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
