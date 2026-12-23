using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.CreateCompanyExpense;

public class CreateCompanyExpenseCommandHandler(
    ICompanyExpenseRepository repository, ICompanyExpenseCategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCompanyExpenseCommand, AppResponse<CompanyExpenseResponse>>
{
    public Task<AppResponse<CompanyExpenseResponse>> Handle(
        CreateCompanyExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await categoryRepository.GetForUpdateAsync(request.CategoryId, ct);
            if (category == null || !category.IsActive)
                return AppResponse<CompanyExpenseResponse>.Fail("Category must exist and be active.");
            if (CompanyCommission.IsCategory(category))
                return AppResponse<CompanyExpenseResponse>.Fail(MessageConstants.CompanyExpense.CommissionNotManual);
            if (category.Code == "OTHER" && request.Amount > 0 && string.IsNullOrWhiteSpace(request.Notes))
                return AppResponse<CompanyExpenseResponse>.Fail("Notes are required for a positive amount in the OTHER category.");
            if (await repository.AnyAsync(x => x.PeriodType == request.PeriodType &&
                    x.PeriodStart == request.PeriodStart && x.CategoryId == request.CategoryId, ct))
                return AppResponse<CompanyExpenseResponse>.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            var expense = request.ToEntity();
            expense.Category = category;
            repository.Add(expense);
            await repository.SaveChangesAsync(ct);
            return AppResponse<CompanyExpenseResponse>.Success(expense.Adapt<CompanyExpenseResponse>());
        }, cancellationToken: cancellationToken);
}
