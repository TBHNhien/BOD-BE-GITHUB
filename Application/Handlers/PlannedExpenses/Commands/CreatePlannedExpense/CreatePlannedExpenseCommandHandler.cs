using Application.Common.Models;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.PlannedExpenses.Commands.CreatePlannedExpense;

public class CreatePlannedExpenseCommandHandler(
    IPlannedExpenseRepository repository, ICompanyExpenseCategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePlannedExpenseCommand, AppResponse<PlannedExpenseResponse>>
{
    public Task<AppResponse<PlannedExpenseResponse>> Handle(
        CreatePlannedExpenseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await categoryRepository.GetForUpdateAsync(request.CategoryId, ct);
            if (category == null || !category.IsActive)
                return AppResponse<PlannedExpenseResponse>.Fail("Category must exist and be active.");

            var expense = new PlannedExpense
            {
                Title = request.Title,
                CategoryId = category.Id,
                Category = category,
                DueDate = request.DueDate,
                Amount = request.Amount,
                Notes = request.Notes
            };
            repository.Add(expense);
            await repository.SaveChangesAsync(ct);
            return AppResponse<PlannedExpenseResponse>.Success(expense.Adapt<PlannedExpenseResponse>());
        }, cancellationToken: cancellationToken);
}
