using Application.Handlers.CompanyExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Commands.UpdateCompanyExpense;

public class UpdateCompanyExpenseCommandValidator : AbstractValidator<UpdateCompanyExpenseCommand>
{
    public UpdateCompanyExpenseCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new CompanyExpenseWriteRequestValidator());
    }
}
