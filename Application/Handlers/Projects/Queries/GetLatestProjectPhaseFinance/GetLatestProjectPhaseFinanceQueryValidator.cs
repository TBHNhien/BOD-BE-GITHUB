using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetLatestProjectPhaseFinance;

public class GetLatestProjectPhaseFinanceQueryValidator : AbstractValidator<GetLatestProjectPhaseFinanceQuery>
{
    public GetLatestProjectPhaseFinanceQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
