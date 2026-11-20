using FluentValidation;

namespace Application.Handlers.Industries.Queries.GetIndustryDetails;

public class GetIndustryDetailsQueryValidator : AbstractValidator<GetIndustryDetailsQuery>
{
    public GetIndustryDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
