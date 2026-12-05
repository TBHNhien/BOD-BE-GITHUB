using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductAiUsages;

public class GetProductAiUsagesQueryValidator : AbstractValidator<GetProductAiUsagesQuery>
{
    public GetProductAiUsagesQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AiModelId)
            .InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.AiModelId.HasValue);
        RuleFor(x => x.Search).MaximumLength(2000);
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => MessageConstants.Validation.PageOutOfRange);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage(_ => MessageConstants.DashBoard.InvalidDateRange);
    }
}
