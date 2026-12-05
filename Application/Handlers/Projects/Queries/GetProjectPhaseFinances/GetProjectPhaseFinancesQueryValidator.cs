using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseFinances;

public class GetProjectPhaseFinancesQueryValidator : AbstractValidator<GetProjectPhaseFinancesQuery>
{
    public GetProjectPhaseFinancesQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => MessageConstants.Validation.PageOutOfRange);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
