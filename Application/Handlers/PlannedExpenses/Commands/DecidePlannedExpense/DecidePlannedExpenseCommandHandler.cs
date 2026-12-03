using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.DecidePlannedExpense;

public class DecidePlannedExpenseCommandHandler(
    IPlannedExpenseRepository repository,
    ICurrentUserService currentUserService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DecidePlannedExpenseCommand, AppResponse<PlannedExpenseResponse>>
{
    public Task<AppResponse<PlannedExpenseResponse>> Handle(
        DecidePlannedExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var expense = await repository.GetForUpdateAsync(request.Id, ct);
            if (expense == null)
                return AppResponse<PlannedExpenseResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            expense.ApprovalStatus = request.Approved
                ? PlannedExpenseApprovalStatus.APPROVED
                : PlannedExpenseApprovalStatus.REJECTED;
            expense.DecidedByUserId = currentUserService.UserId;
            expense.DecidedAt = dateTimeService.UtcNow;
            await repository.SaveChangesAsync(ct);

            // Read back through the reporting query so a deleted category still resolves its name.
            var saved = await repository.GetListForReportingAsync(x => x.Id == expense.Id, ct);
            return AppResponse<PlannedExpenseResponse>.Success(saved[0]);
        }, cancellationToken: cancellationToken);
}
