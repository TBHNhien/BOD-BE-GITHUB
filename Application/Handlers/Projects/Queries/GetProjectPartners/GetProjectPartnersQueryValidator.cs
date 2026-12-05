using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectPartners;

public class GetProjectPartnersQueryValidator : AbstractValidator<GetProjectPartnersQuery>
{
    public GetProjectPartnersQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
