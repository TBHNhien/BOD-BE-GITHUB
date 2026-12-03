using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.DeleteSaasSubscription;

public class DeleteSaasSubscriptionCommandHandler(ISaasSubscriptionRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteSaasSubscriptionCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteSaasSubscriptionCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var subscription = await repository.GetForUpdateAsync(request.Id, ct);
            if (subscription == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            repository.Remove(subscription);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
