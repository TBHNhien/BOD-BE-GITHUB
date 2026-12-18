using FluentValidation;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoles;

public class GetResourceRolesQueryValidator : AbstractValidator<GetResourceRolesQuery>
{
    public GetResourceRolesQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(200);
    }
}
