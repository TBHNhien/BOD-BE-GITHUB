using FluentValidation;

namespace Application.Handlers.PlannedExpenses.Queries.GetPlannedExpenses;

public class GetPlannedExpensesQueryValidator : AbstractValidator<GetPlannedExpensesQuery>
{
    public GetPlannedExpensesQueryValidator()
    {
        RuleFor(x => x.To)
            .Must((query, to) => !to.HasValue || !query.From.HasValue || to.Value >= query.From.Value)
            .WithMessage("To must be on or after From.");
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.CategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
