using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectProducts;

public class GetProjectProductsQueryValidator : AbstractValidator<GetProjectProductsQuery>
{
    public GetProjectProductsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
