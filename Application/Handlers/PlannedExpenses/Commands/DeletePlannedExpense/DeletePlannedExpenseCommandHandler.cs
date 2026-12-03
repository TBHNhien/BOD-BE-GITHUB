using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.DeletePlannedExpense;

public class DeletePlannedExpenseCommandHandler(IPlannedExpenseRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeletePlannedExpenseCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeletePlannedExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var expense = await repository.GetForUpdateAsync(request.Id, ct);
            if (expense == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            repository.Remove(expense);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
