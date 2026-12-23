using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.UpdateCompanyExpense;

public class UpdateCompanyExpenseCommandHandler(
    ICompanyExpenseRepository repository, ICompanyExpenseCategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateCompanyExpenseCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateCompanyExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var expense = await repository.GetForUpdateAsync(request.Id, ct);
            if (expense == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            var category = await categoryRepository.GetForUpdateIncludingDeletedAsync(request.CategoryId, ct);
            var sameSlot = expense.CategoryId == request.CategoryId && expense.PeriodType == request.PeriodType &&
                expense.PeriodStart == request.PeriodStart;
            if (category == null || ((!category.IsActive || category.DeletedAt != null) && !sameSlot))
                return AppResponse.Fail("Category must exist and be active when creating or moving an expense.");
            if (CompanyCommission.IsCategory(category))
                return AppResponse.Fail(MessageConstants.CompanyExpense.CommissionNotManual);
            if (category.Code == "OTHER" && request.Amount > 0 && string.IsNullOrWhiteSpace(request.Notes))
                return AppResponse.Fail("Notes are required for a positive amount in the OTHER category.");

            if (!sameSlot && await repository.AnyAsync(x =>
                    x.PeriodType == request.PeriodType && x.PeriodStart == request.PeriodStart &&
                    x.CategoryId == request.CategoryId, ct))
                return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            request.ApplyTo(expense);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
