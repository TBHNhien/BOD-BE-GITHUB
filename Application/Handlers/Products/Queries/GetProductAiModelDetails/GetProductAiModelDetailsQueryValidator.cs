using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductAiModelDetails;

public class GetProductAiModelDetailsQueryValidator : AbstractValidator<GetProductAiModelDetailsQuery>
{
    public GetProductAiModelDetailsQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AiModelId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage(_ => MessageConstants.DashBoard.InvalidDateRange);
    }
}
