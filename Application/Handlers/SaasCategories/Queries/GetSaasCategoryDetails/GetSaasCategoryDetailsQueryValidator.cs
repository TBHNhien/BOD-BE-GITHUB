using FluentValidation;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategoryDetails;

public class GetSaasCategoryDetailsQueryValidator : AbstractValidator<GetSaasCategoryDetailsQuery>
{
    public GetSaasCategoryDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
