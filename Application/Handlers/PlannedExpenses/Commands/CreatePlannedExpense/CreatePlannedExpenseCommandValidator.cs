using Application.Handlers.PlannedExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.PlannedExpenses.Commands.CreatePlannedExpense;

public class CreatePlannedExpenseCommandValidator : AbstractValidator<CreatePlannedExpenseCommand>
{
    public CreatePlannedExpenseCommandValidator()
    {
        Include(new PlannedExpenseWriteRequestValidator());
    }
}
