using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectSaasSubscriptions;

public class GetProjectSaasSubscriptionsQueryValidator : AbstractValidator<GetProjectSaasSubscriptionsQuery>
{
    public GetProjectSaasSubscriptionsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
