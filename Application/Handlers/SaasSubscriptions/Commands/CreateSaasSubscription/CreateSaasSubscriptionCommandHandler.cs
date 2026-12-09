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

            var product = await productRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.ProductId!.Value,
                asNoTracking: true,
                cancellationToken: ct);
            if (product == null)
                return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.Product.NotFound);

            SaasCategory? category = null;
            if (request.SaasCategoryId is { } saasCategoryId)
            {
                category = await saasCategoryRepository.GetActiveByIdAsync(saasCategoryId, ct);
                if (category == null)
                    return AppResponse<SaasSubscriptionResponse>.Fail(MessageConstants.SaasCategory.NotFoundOrInactive);

                if (category.ProductId != product.Id)
                    return AppResponse<SaasSubscriptionResponse>.Fail(
                        "Selected SaaS package does not belong to the selected product.");
            }

            var subscription = new SaasSubscription { StartDate = request.StartDate };
            request.ApplyTo(subscription);
            subscription.PartnerId = partner.Id;
            subscription.CustomerName = partner.Name;
            subscription.ProductId = product.Id;
            subscription.ProductName = product.Name;
            subscription.BillingCycle = request.BillingCycle ?? category?.BillingCycle;
            subscription.ListPrice = category?.Price;
            if (!subscription.Mrr.HasValue && category?.Price is { } categoryPrice)
                subscription.Mrr = (subscription.BillingCycle ?? category.BillingCycle).ToMonthlyAmount(categoryPrice);
            if (subscription.Status == SaasSubscriptionStatus.RENEWED && !subscription.RenewedAt.HasValue)
                subscription.RenewedAt = subscription.EndDate;

            repository.Add(subscription);
            await repository.SaveChangesAsync(ct);

            var response = SaasSubscriptionResponse.FromEntity(subscription, partner, product, category);
            return AppResponse<SaasSubscriptionResponse>.Success(response);
        }, cancellationToken: cancellationToken);
}
