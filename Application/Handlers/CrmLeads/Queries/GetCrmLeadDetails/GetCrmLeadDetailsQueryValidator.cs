using FluentValidation;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeadDetails;

public class GetCrmLeadDetailsQueryValidator : AbstractValidator<GetCrmLeadDetailsQuery>
{
    public GetCrmLeadDetailsQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
