using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;

public class GetDigitalTransformationRevenueSummaryQueryValidator
    : AbstractValidator<GetDigitalTransformationRevenueSummaryQuery>
{
    public GetDigitalTransformationRevenueSummaryQueryValidator()
    {
        RuleFor(x => x.ProvinceId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.DigitalTransformation.InvalidProvinceId)
            .When(x => x.ProvinceId.HasValue);

        RuleFor(x => x)
            .Must(x => !((x.From.HasValue || x.To.HasValue) && (x.Year.HasValue || x.Quarter.HasValue)))
            .WithMessage(_ => MessageConstants.DigitalTransformation.ConflictingPeriodFilters);

        RuleFor(x => x)
            .Must(x => x.From!.Value <= x.To!.Value)
            .WithMessage(_ => MessageConstants.DigitalTransformation.FromAfterTo)
            .When(x => x.From.HasValue && x.To.HasValue);

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage(_ => MessageConstants.DigitalTransformation.InvalidYear)
            .When(x => x.Year.HasValue);

        RuleFor(x => x.Quarter)
            .InclusiveBetween(1, 4).WithMessage(_ => MessageConstants.DigitalTransformation.InvalidQuarter)
            .When(x => x.Quarter.HasValue);

        RuleFor(x => x.Year)
            .NotNull().WithMessage(_ => MessageConstants.DigitalTransformation.YearRequiredForQuarter)
            .When(x => x.Quarter.HasValue);

        RuleFor(x => x.Currency)
            .Matches("^[A-Z]{3}$").WithMessage(_ => MessageConstants.Validation.InvalidCurrencyCode)
            .When(x => x.Currency != null);
    }
}
