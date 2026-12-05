using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;

public class CreateSaasSubscriptionCommandHandler(
    ISaasSubscriptionRepository repository, IProductRepository productRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasSubscriptionCommand, AppResponse<SaasSubscriptionResponse>>
{
    public Task<AppResponse<SaasSubscriptionResponse>> Handle(
        CreateSaasSubscriptionCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.ProductId is { } productId && !await productRepository.AnyAsync(x => x.Id == productId, ct))
                return AppResponse<SaasSubscriptionResponse>.Fail("Product does not exist.");

            var subscription = new SaasSubscription { StartDate = request.StartDate };
            request.ApplyTo(subscription);
            repository.Add(subscription);
            await repository.SaveChangesAsync(ct);
            return AppResponse<SaasSubscriptionResponse>.Success(subscription.Adapt<SaasSubscriptionResponse>());
        }, cancellationToken: cancellationToken);
}
