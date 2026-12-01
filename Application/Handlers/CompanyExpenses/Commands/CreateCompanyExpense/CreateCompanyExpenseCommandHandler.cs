using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.CompanyExpenses.Commands.CreateCompanyExpense;

public class CreateCompanyExpenseCommandHandler(ICompanyExpenseRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCompanyExpenseCommand, AppResponse<CompanyExpenseResponse>>
{
    public async Task<AppResponse<CompanyExpenseResponse>> Handle(
        CreateCompanyExpenseCommand request, CancellationToken cancellationToken)
    {
        var expense = request.ToEntity();
        await unitOfWork.ExecuteInTransactionAsync(_ =>
        {
            repository.Add(expense);
            return Task.CompletedTask;
        }, cancellationToken: cancellationToken);

        return AppResponse<CompanyExpenseResponse>.Success(expense.Adapt<CompanyExpenseResponse>());
    }
}
