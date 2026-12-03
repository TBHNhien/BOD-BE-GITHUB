using Application.Handlers.PlannedExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.PlannedExpenses.Commands.UpdatePlannedExpense;

public class UpdatePlannedExpenseCommandValidator : AbstractValidator<UpdatePlannedExpenseCommand>
{
    public UpdatePlannedExpenseCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new PlannedExpenseWriteRequestValidator());
    }
}
