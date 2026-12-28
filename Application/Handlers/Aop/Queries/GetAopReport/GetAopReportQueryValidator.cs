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
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.Period)
            .NotEmpty()
            .Must(p => AopConstants.TryParsePeriod(p, out _))
            .WithMessage("Kỳ báo cáo phải là 'year' hoặc 'month'.");

        When(x => AopConstants.TryParsePeriod(x.Period, out var p) && p == AopReportPeriod.Month, () =>
        {
            RuleFor(x => x.Month)
                .NotNull()
                .WithMessage("Tháng bắt buộc khi period=month.")
                .InclusiveBetween(1, 12)
                .WithMessage("Tháng phải nằm trong khoảng 1–12.");
        });

        When(x => AopConstants.TryParsePeriod(x.Period, out var p) && p == AopReportPeriod.Year, () =>
        {
            RuleFor(x => x.Month)
                .Null()
                .WithMessage("Không truyền tham số month khi period=year.");
        });
    }
}
