using Application.Handlers.CompanyExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Commands.CreateCompanyExpense;

public class CreateCompanyExpenseCommandValidator : AbstractValidator<CreateCompanyExpenseCommand>
{
    public CreateCompanyExpenseCommandValidator()
    {
        Include(new CompanyExpenseWriteRequestValidator());
    }
}
