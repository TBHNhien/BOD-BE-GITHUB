using Application.Handlers.Products.DTOs;
using FluentValidation;

namespace Application.Handlers.Products.Commands.UpdateProductPartners;

public class UpdateProductPartnersCommandValidator : AbstractValidator<UpdateProductPartnersCommand>
{
    public UpdateProductPartnersCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Items!).NotNull().SetValidator(new ProductPartnerLinksValidator());
    }
}
