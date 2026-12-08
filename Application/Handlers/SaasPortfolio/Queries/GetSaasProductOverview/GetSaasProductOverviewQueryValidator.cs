using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;

public class GetSaasProductOverviewQueryValidator : AbstractValidator<GetSaasProductOverviewQuery>
{
    public GetSaasProductOverviewQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);

        RuleFor(x => x.PeriodType)
            .NotNull().WithMessage("periodType is required.")
            .Must(p => p is DashboardPeriodType.Month or DashboardPeriodType.Year)
            .WithMessage("periodType must be Month or Year.");

        RuleFor(x => x.Year)
            .NotNull().WithMessage("year is required.")
            .InclusiveBetween(2000, 2100);

        RuleFor(x => x.Month)
            .NotNull().WithMessage("month is required when periodType is Month.")
            .InclusiveBetween(1, 12)
            .When(x => x.PeriodType == DashboardPeriodType.Month);

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue);

        RuleFor(x => x.Currency)
            .Matches("^[A-Z]{3}$").WithMessage(_ => MessageConstants.Validation.InvalidCurrencyCode)
            .When(x => !string.IsNullOrWhiteSpace(x.Currency));
    }
}
