using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Commands.DeleteCompanyExpense;

public class DeleteCompanyExpenseCommandValidator : AbstractValidator<DeleteCompanyExpenseCommand>
{
    public DeleteCompanyExpenseCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
