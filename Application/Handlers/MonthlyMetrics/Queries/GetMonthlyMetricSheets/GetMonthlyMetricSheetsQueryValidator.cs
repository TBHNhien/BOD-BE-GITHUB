using FluentValidation;

namespace Application.Handlers.MonthlyMetrics.Queries.GetMonthlyMetricSheets;

public class GetMonthlyMetricSheetsQueryValidator : AbstractValidator<GetMonthlyMetricSheetsQuery>
{
    // Three years of history plus the two years a comparison can reach back.
    private const int MaxMonths = 60;

    public GetMonthlyMetricSheetsQueryValidator()
    {
        RuleFor(x => x.From).Must(date => date.Day == 1)
            .WithMessage("From must be the first day of a month.");
        RuleFor(x => x.To).Must(date => date.Day == 1)
            .WithMessage("To must be the first day of a month.")
            .GreaterThanOrEqualTo(x => x.From)
            .Must((query, to) => (to.Year - query.From.Year) * 12 + to.Month - query.From.Month < MaxMonths)
            .WithMessage($"The range cannot span more than {MaxMonths} months.");
        RuleFor(x => x.Section).IsInEnum();
    }
}
