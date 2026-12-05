using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeads;

public class GetCrmLeadsQueryValidator : AbstractValidator<GetCrmLeadsQuery>
{
    public GetCrmLeadsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
