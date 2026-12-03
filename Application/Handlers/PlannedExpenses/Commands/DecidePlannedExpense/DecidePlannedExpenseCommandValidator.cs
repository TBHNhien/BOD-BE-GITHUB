using FluentValidation;

namespace Application.Handlers.PlannedExpenses.Commands.DecidePlannedExpense;

public class DecidePlannedExpenseCommandValidator : AbstractValidator<DecidePlannedExpenseCommand>
{
    public DecidePlannedExpenseCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
