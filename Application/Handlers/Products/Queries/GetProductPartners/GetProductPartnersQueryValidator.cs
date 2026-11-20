using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductPartners;

public class GetProductPartnersQueryValidator : AbstractValidator<GetProductPartnersQuery>
{
    public GetProductPartnersQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
