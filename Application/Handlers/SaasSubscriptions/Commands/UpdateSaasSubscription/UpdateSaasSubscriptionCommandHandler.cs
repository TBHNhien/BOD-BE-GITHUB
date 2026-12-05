using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;

public class UpdateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository, IProductRepository productRepository, IUnitOfWork unitOfWork)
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
                return AppResponse<SaasSubscriptionResponse>.Fail("Product does not exist.");

            request.ApplyTo(subscription);
            await repository.SaveChangesAsync(ct);
            return AppResponse<SaasSubscriptionResponse>.Success(subscription.Adapt<SaasSubscriptionResponse>());
        }, cancellationToken: cancellationToken);
}
