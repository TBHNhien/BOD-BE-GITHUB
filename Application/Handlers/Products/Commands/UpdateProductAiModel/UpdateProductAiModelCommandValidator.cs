using Application.Common.Constants;
using Application.Handlers.Products.DTOs;
using FluentValidation;

namespace Application.Handlers.Products.Commands.UpdateProductAiModel;

public class UpdateProductAiModelCommandValidator : AbstractValidator<UpdateProductAiModelCommand>
{
    public UpdateProductAiModelCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.AiModelId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ModelName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ExternalKey).MaximumLength(150);
        RuleFor(x => x.Status)
            .NotEmpty()
            .MaximumLength(50)
            .Must(ProductAiValidationRules.AllowedStatuses.Contains)
            .WithMessage(_ => MessageConstants.Validation.InvalidProductAiModelStatus);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.InputPricePerMillion)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 6, true)
            .When(x => x.InputPricePerMillion.HasValue);
        RuleFor(x => x.CachedInputPricePerMillion)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 6, true)
            .When(x => x.CachedInputPricePerMillion.HasValue);
        RuleFor(x => x.OutputPricePerMillion)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 6, true)
            .When(x => x.OutputPricePerMillion.HasValue);
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .Must(c => ProductAiValidationRules.CurrencyCodeRegex().IsMatch(c))
            .WithMessage(_ => MessageConstants.Validation.InvalidCurrencyCode);
    }
}
