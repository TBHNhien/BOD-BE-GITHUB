using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectContract;

public class GetProjectContractQueryValidator : AbstractValidator<GetProjectContractQuery>
{
    public GetProjectContractQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
