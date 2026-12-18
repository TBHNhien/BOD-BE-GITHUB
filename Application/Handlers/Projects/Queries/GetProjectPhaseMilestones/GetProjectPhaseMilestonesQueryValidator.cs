using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseMilestones;

public class GetProjectPhaseMilestonesQueryValidator : AbstractValidator<GetProjectPhaseMilestonesQuery>
{
    public GetProjectPhaseMilestonesQueryValidator()
    {
        RuleFor(query => query.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(query => query.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
