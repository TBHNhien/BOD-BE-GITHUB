using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Hr.Queries.GetHrEmployees;

public class GetHrEmployeesQueryValidator : AbstractValidator<GetHrEmployeesQuery>
{
    public GetHrEmployeesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x)
            .Must(x => !x.JoinDateFrom.HasValue || !x.JoinDateTo.HasValue || x.JoinDateFrom <= x.JoinDateTo)
            .WithMessage("JoinDateFrom must be less than or equal to JoinDateTo.");
    }
}
