using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectPhases;

public class GetProjectPhasesQueryValidator : AbstractValidator<GetProjectPhasesQuery>
{
    public GetProjectPhasesQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
