using FluentValidation;

namespace Application.Handlers.OrgUnits.Queries.GetOrgUnitDetails;

public class GetOrgUnitDetailsQueryValidator : AbstractValidator<GetOrgUnitDetailsQuery>
{
    public GetOrgUnitDetailsQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
