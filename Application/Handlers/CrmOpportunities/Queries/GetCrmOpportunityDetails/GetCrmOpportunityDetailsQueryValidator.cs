using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;

public class GetCrmOpportunityDetailsQueryValidator : AbstractValidator<GetCrmOpportunityDetailsQuery>
{
    public GetCrmOpportunityDetailsQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
