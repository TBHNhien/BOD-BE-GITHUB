using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectLookups;

public class GetProjectLookupsQueryValidator : AbstractValidator<GetProjectLookupsQuery>
{
    public GetProjectLookupsQueryValidator()
    {
        RuleFor(x => x.ProvinceId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ProvinceId.HasValue);
    }
}
