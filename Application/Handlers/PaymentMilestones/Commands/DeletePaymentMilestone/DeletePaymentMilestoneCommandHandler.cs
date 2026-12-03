using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.DeletePaymentMilestone;

public class DeletePaymentMilestoneCommandHandler(IPaymentMilestoneRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeletePaymentMilestoneCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeletePaymentMilestoneCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var milestone = await repository.GetForUpdateAsync(request.Id, ct);
            if (milestone == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            repository.Remove(milestone);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
