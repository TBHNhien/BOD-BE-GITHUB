using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunities;

public class GetCrmOpportunitiesQueryValidator : AbstractValidator<GetCrmOpportunitiesQuery>
{
    public GetCrmOpportunitiesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
