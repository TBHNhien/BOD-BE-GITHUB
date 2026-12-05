using FluentValidation;

namespace Application.Handlers.Partners.Queries.GetPartnerDetails;

public class GetPartnerDetailsQueryValidator : AbstractValidator<GetPartnerDetailsQuery>
{
    public GetPartnerDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
