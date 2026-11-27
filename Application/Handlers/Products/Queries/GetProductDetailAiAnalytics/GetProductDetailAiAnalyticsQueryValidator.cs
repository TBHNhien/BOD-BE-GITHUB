using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductDetailAiAnalytics;

public class GetProductDetailAiAnalyticsQueryValidator : AbstractValidator<GetProductDetailAiAnalyticsQuery>
{
    public GetProductDetailAiAnalyticsQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AiModelId)
            .InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.AiModelId.HasValue);
        RuleFor(x => x.PeriodType).IsInEnum().When(x => x.PeriodType.HasValue);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.Quarter).InclusiveBetween(1, 4).When(x => x.Quarter.HasValue);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue);
        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage(_ => MessageConstants.DashBoard.InvalidDateRange);
    }
}
