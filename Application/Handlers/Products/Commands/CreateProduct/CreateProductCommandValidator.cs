using Application.Common.Constants;
using FluentValidation;
using Application.Handlers.Products.DTOs;

namespace Application.Handlers.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Partners!).SetValidator(new ProductPartnerLinksValidator())
            .When(x => x.Partners != null);
        RuleFor(x => x.PartnerIds)
            .Must(ids => ids == null || ids.Distinct().Count() == ids.Length)
            .WithMessage(_ => MessageConstants.Validation.DuplicatePartnerLinks);
        RuleForEach(x => x.PartnerIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Code).MaximumLength(100)
            .Must(code => !code!.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Code"))
            .When(x => x.Code != null);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Status).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PricingModel).MaximumLength(100);
        RuleFor(x => x.IndustryIds)
            .Must(ids => ids == null || ids.Distinct().Count() == ids.Length)
            .WithMessage(_ => MessageConstants.Validation.DuplicateIndustryIds);
        RuleForEach(x => x.IndustryIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.OwnerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.OwnerUserId.HasValue);
        RuleFor(x => x.DemoUrl).MaximumLength(2048)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage(_ => MessageConstants.Validation.InvalidDemoUrl)
            .When(x => x.DemoUrl != null);
        RuleFor(x => x.InitialCost)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(19, 2, true)
            .When(x => x.InitialCost.HasValue);
        RuleFor(x => x.InitialCostDate)
            .NotNull().WithMessage("initialCostDate is required when initialCost is provided.")
            .When(x => x.InitialCost.HasValue);
        RuleFor(x => x.InitialCostDate)
            .Must(date => date!.Value.Year is >= 2000 and <= 2100)
            .WithMessage("initialCostDate year must be between 2000 and 2100.")
            .When(x => x.InitialCostDate.HasValue);
        RuleFor(x => x.InitialCostNote)
            .MaximumLength(1000)
            .Must(note => !note!.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("InitialCostNote"))
            .When(x => x.InitialCostNote != null);
    }
}
