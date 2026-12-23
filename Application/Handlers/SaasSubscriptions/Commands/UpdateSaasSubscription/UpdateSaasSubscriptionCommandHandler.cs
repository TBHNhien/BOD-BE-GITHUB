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

            var isClosedWon = (await repository.GetClosedWonIdsAsync([subscription.Id], ct)).Count > 0;
            if (!isClosedWon && request.CommissionAmount > 0 && request.CommissionAmount != subscription.CommissionAmount)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Crm.SaasCommissionRequiresWonDeal);

            var partnerId = request.PartnerId!.Value;
            if (subscription.ProjectId.HasValue && partnerId != subscription.PartnerId)
                return AppResponse<SaasSubscriptionResponse>.Fail(
                    MessageConstants.Project.UnlinkSaasSubscriptionsBeforeCustomerChange, statusCode: HttpStatusCode.Conflict);

            var productId = request.ProductId!.Value;
            var categoryChanged = request.SaasCategoryId != subscription.SaasCategoryId;
            var assignmentChanged = partnerId != subscription.PartnerId || productId != subscription.ProductId || categoryChanged;
            var partner = assignmentChanged
                ? await partnerRepository.GetForUpdateAsync(partnerId, ct)
                : await repository.GetPartnerByIdIncludingDeletedAsync(partnerId, ct);
            if (partner == null || (assignmentChanged && !partner.IsCustomer))
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Project.CustomerInvalid);

            var product = assignmentChanged
                ? await productRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == productId,
                    asNoTracking: true,
                    cancellationToken: ct)
                : await repository.GetProductByIdIncludingDeletedAsync(productId, ct);
            if (product == null)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

            var category = await saasCategoryRepository.GetForUpdateAsync(request.SaasCategoryId!.Value, ct);
            if (category == null || (categoryChanged && !category.IsActive))
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);

            if (category.ProductId != product.Id)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Crm.SaasCategoryProductMismatch);

            var existingBillingCycle = subscription.BillingCycle;
            var billingCycle = request.BillingCycle ??
                (categoryChanged ? category.BillingCycle : existingBillingCycle ?? category.BillingCycle);
            request.ApplyTo(subscription);
            subscription.PartnerId = partner.Id;
            subscription.CustomerName = partner.Name;
            subscription.ProductId = product.Id;
            subscription.ProductName = product.Name;
            subscription.BillingCycle = billingCycle;

            if (categoryChanged)
            {
                subscription.ListPrice = category.Price;
                if (!subscription.Mrr.HasValue && category.Price is { } categoryPrice)
                    subscription.Mrr = billingCycle.ToMonthlyAmount(categoryPrice);
            }

            if (subscription.Status == SaasSubscriptionStatus.RENEWED && !subscription.RenewedAt.HasValue)
                subscription.RenewedAt = subscription.EndDate;

            await repository.SaveChangesAsync(ct);

            var response = SaasSubscriptionResponse.FromEntity(subscription, partner, product, category);
            response.IsClosedWon = isClosedWon;
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
