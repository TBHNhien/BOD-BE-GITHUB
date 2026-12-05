using Application.Common.Constants;
using Application.Handlers.Products.DTOs;
using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductAiModels;

public class GetProductAiModelsQueryValidator : AbstractValidator<GetProductAiModelsQuery>
{
    public GetProductAiModelsQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Status)
            .MaximumLength(50)
            .Must(s => ProductAiValidationRules.AllowedStatuses.Contains(s!))
            .WithMessage(_ => MessageConstants.Validation.InvalidProductAiModelStatus)
            .When(x => !string.IsNullOrEmpty(x.Status));
        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage(_ => MessageConstants.DashBoard.InvalidDateRange);
    }
}
