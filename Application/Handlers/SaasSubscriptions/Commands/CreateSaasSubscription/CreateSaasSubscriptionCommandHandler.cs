using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;

public class CreateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository,
    IPartnerRepository partnerRepository,
    IProductRepository productRepository,
    ISaasCategoryRepository saasCategoryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasSubscriptionCommand, AppResponse<SaasSubscriptionResponse>>
{
    public Task<AppResponse<SaasSubscriptionResponse>> Handle(
        CreateSaasSubscriptionCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var partner = await partnerRepository.GetForUpdateAsync(request.PartnerId!.Value, ct);
            if (partner == null || !partner.IsCustomer)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);

            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                category = await saasCategoryRepository.GetActiveWithProductsAsync(saasCategoryId, ct);
                if (category == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);
            }

            Product? resolvedProduct = null;
            ulong? resolvedProductId;
            string resolvedProductName;

            if (category is { CategoryProducts.Count: 1 })
            {
                // Case 1: Single-product package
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
                // Case 2: Multi-product combo package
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
                // Case 3 & 4: Category has no linked products OR custom subscription (saasCategoryId == null)
                if (!request.ProductId.HasValue)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "productId is required when no product-linked SaaS category is selected.");

                resolvedProduct = await productRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.ProductId.Value,
                    asNoTracking: true,
                    cancellationToken: ct);
                if (resolvedProduct == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

                resolvedProductId = resolvedProduct.Id;
                resolvedProductName = resolvedProduct.Name;
            }

            var subscription = new SaasSubscription { StartDate = request.StartDate };
            request.ApplyTo(subscription);
            subscription.PartnerId = partner.Id;
            subscription.CustomerName = partner.Name;
            subscription.ProductId = resolvedProductId;
            subscription.ProductName = resolvedProductName;
            subscription.BillingCycle = request.BillingCycle ?? category?.BillingCycle;
            subscription.ListPrice = category?.Price;
            if (!subscription.Mrr.HasValue && category?.Price is { } categoryPrice)
                subscription.Mrr = (subscription.BillingCycle ?? category.BillingCycle).ToMonthlyAmount(categoryPrice);
            if (subscription.Status == SaasSubscriptionStatus.RENEWED && !subscription.RenewedAt.HasValue)
                subscription.RenewedAt = subscription.EndDate;

            repository.Add(subscription);
            await repository.SaveChangesAsync(ct);

            var response = SaasSubscriptionResponse.FromEntity(subscription, partner, resolvedProduct, category);
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
