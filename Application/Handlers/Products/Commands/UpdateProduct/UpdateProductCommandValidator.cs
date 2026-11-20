using FluentValidation;
using Application.Handlers.Products.DTOs;

namespace Application.Handlers.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Partners).NotNull().When(x => x.PartnersSpecified);
        RuleFor(x => x.Partners!).SetValidator(new ProductPartnerLinksValidator())
            .When(x => x.Partners != null);
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Status).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PricingModel).MaximumLength(100);
        RuleFor(x => x.IndustryIds).NotNull()
            .When(x => x.IndustryIdsSpecified);
        RuleFor(x => x.IndustryIds)
            .Must(ids => ids == null || ids.Distinct().Count() == ids.Length)
            .WithMessage("IndustryIds must not contain duplicate IDs.");
        RuleForEach(x => x.IndustryIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.OwnerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.OwnerUserId.HasValue);
        RuleFor(x => x.DemoUrl).MaximumLength(2048)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("DemoUrl must be an absolute HTTP or HTTPS URL.")
            .When(x => x.DemoUrl != null);
    }
}
