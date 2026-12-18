using FluentValidation;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoleDetails;

public class GetResourceRoleDetailsQueryValidator : AbstractValidator<GetResourceRoleDetailsQuery>
{
    public GetResourceRoleDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
