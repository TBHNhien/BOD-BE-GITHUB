using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Aop.Queries.GetAopReport;

public sealed class GetAopReportQueryValidator : AbstractValidator<GetAopReportQuery>
{
    public GetAopReportQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.Period)
            .NotEmpty()
            .Must(p => AopConstants.TryParsePeriod(p, out _))
            .WithMessage(_ => L.Get("Aop_ReportPeriodInvalid"));

        When(x => AopConstants.TryParsePeriod(x.Period, out var p) && p == AopReportPeriod.Month, () =>
        {
            RuleFor(x => x.Month)
                .NotNull()
                .WithMessage(_ => L.Get("Aop_ReportMonthRequired"))
                .InclusiveBetween(1, 12)
                .WithMessage(_ => L.Get("Aop_MonthRange"));
        });

        When(x => AopConstants.TryParsePeriod(x.Period, out var p) && p == AopReportPeriod.Year, () =>
        {
            RuleFor(x => x.Month)
                .Null()
                .WithMessage(_ => L.Get("Aop_ReportMonthNotAllowedForYear"));
        });
    }
}
