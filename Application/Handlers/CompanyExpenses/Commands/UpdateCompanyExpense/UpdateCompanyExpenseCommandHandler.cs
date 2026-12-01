using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.UpdateCompanyExpense;

public class UpdateCompanyExpenseCommandHandler(ICompanyExpenseRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateCompanyExpenseCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateCompanyExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var expense = await repository.GetForUpdateAsync(request.Id, ct);
            if (expense == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            if ((expense.PeriodType != request.PeriodType || expense.PeriodStart != request.PeriodStart ||
                 expense.Category != request.Category) && await repository.AnyAsync(x =>
                    x.PeriodType == request.PeriodType && x.PeriodStart == request.PeriodStart &&
                    x.Category == request.Category, ct))
                return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            request.ApplyTo(expense);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
