using FluentValidation;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;

public class GetExecutiveManualEntriesQueryValidator : AbstractValidator<GetExecutiveManualEntriesQuery>
{
    // A year plus the year it is compared with, with room for a three-year trend.
    private const int MaxMonths = 60;

    public GetExecutiveManualEntriesQueryValidator()
    {
        RuleFor(x => x.From).Must(date => date.Day == 1)
            .WithMessage("From must be the first day of a month.");
        RuleFor(x => x.To).Must(date => date.Day == 1)
            .WithMessage("To must be the first day of a month.")
            .GreaterThanOrEqualTo(x => x.From)
            .Must((query, to) => (to.Year - query.From.Year) * 12 + to.Month - query.From.Month < MaxMonths)
            .WithMessage($"The range cannot span more than {MaxMonths} months.");
    }
}
