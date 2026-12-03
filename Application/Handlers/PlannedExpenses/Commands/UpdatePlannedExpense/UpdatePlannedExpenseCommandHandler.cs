using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using Mapster;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.UpdatePlannedExpense;

public class UpdatePlannedExpenseCommandHandler(
    IPlannedExpenseRepository repository, ICompanyExpenseCategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePlannedExpenseCommand, AppResponse<PlannedExpenseResponse>>
{
    public Task<AppResponse<PlannedExpenseResponse>> Handle(
        UpdatePlannedExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var expense = await repository.GetForUpdateAsync(request.Id, ct);
            if (expense == null)
                return AppResponse<PlannedExpenseResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            // An expense may keep a category that was deactivated or deleted after it was planned.
            var category = await categoryRepository.GetForUpdateIncludingDeletedAsync(request.CategoryId, ct);
            var sameCategory = expense.CategoryId == request.CategoryId;
            if (category == null || ((!category.IsActive || category.DeletedAt != null) && !sameCategory))
                return AppResponse<PlannedExpenseResponse>.Fail("Category must exist and be active when it is changed.");

            // What was approved is the amount, the category and the due date. Changing any of them needs a new decision.
            var decisionIsStale = expense.ApprovalStatus != PlannedExpenseApprovalStatus.PENDING &&
                (expense.Amount != request.Amount || !sameCategory || expense.DueDate != request.DueDate);
            if (decisionIsStale)
            {
                expense.ApprovalStatus = PlannedExpenseApprovalStatus.PENDING;
                expense.DecidedByUserId = null;
                expense.DecidedAt = null;
            }

            expense.Title = request.Title;
            expense.CategoryId = category.Id;
            expense.Category = category;
            expense.DueDate = request.DueDate;
            expense.Amount = request.Amount;
            expense.Notes = request.Notes;

            await repository.SaveChangesAsync(ct);
            return AppResponse<PlannedExpenseResponse>.Success(expense.Adapt<PlannedExpenseResponse>());
        }, cancellationToken: cancellationToken);
}
