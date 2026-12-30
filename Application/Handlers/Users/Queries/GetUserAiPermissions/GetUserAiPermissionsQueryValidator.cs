using FluentValidation;

namespace Application.Handlers.Users.Queries.GetUserAiPermissions;

public sealed class GetUserAiPermissionsQueryValidator : AbstractValidator<GetUserAiPermissionsQuery>
{
    public GetUserAiPermissionsQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0UL);
    }
}
