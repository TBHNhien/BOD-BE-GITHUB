using Application.Common.Constants;
using Application.Handlers.Roles.Queries.GetRoles;
using FluentValidation;

namespace Application.Handlers.Roles.Validators;

public class GetRolesQueryValidator : AbstractValidator<GetRolesQuery>
{
    public GetRolesQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
