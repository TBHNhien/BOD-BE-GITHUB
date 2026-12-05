using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectPhase;

public class GetProjectPhaseQueryValidator : AbstractValidator<GetProjectPhaseQuery>
{
    public GetProjectPhaseQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
