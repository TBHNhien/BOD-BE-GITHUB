using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectDetails;

public class GetProjectDetailsQueryValidator : AbstractValidator<GetProjectDetailsQuery>
{
    public GetProjectDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
