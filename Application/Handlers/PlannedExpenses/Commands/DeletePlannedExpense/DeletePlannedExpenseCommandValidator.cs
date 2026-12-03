using FluentValidation;

namespace Application.Handlers.PlannedExpenses.Commands.DeletePlannedExpense;

public class DeletePlannedExpenseCommandValidator : AbstractValidator<DeletePlannedExpenseCommand>
{
    public DeletePlannedExpenseCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
