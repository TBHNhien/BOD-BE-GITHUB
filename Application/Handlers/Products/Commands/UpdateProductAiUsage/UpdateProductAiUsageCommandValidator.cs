using Application.Common.Constants;
using Application.Handlers.Products.DTOs;
using FluentValidation;

namespace Application.Handlers.Products.Commands.UpdateProductAiUsage;

public class UpdateProductAiUsageCommandValidator : AbstractValidator<UpdateProductAiUsageCommand>
{
    public UpdateProductAiUsageCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.UsageId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductAiModelId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.UsageDate).NotEqual(default(DateOnly));
        RuleFor(x => x.TaskName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RequestCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ErrorCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.InputTokens).GreaterThanOrEqualTo(0L);
        RuleFor(x => x.CachedInputTokens).GreaterThanOrEqualTo(0L);
        RuleFor(x => x.OutputTokens).GreaterThanOrEqualTo(0L);
        RuleFor(x => x.Cost)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 6, true)
            .When(x => x.Cost.HasValue);
        RuleFor(x => x.Currency)
            .Length(3)
            .Must(c => ProductAiValidationRules.CurrencyCodeRegex().IsMatch(c!))
            .WithMessage(_ => MessageConstants.Validation.InvalidCurrencyCode)
            .When(x => !string.IsNullOrEmpty(x.Currency));
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
