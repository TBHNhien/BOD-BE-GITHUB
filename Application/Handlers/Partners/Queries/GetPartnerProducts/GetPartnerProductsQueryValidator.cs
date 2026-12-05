using FluentValidation;

namespace Application.Handlers.Partners.Queries.GetPartnerProducts;

public class GetPartnerProductsQueryValidator : AbstractValidator<GetPartnerProductsQuery>
{
    public GetPartnerProductsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
