using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategories;

public class GetSaasCategoriesQueryValidator : AbstractValidator<GetSaasCategoriesQuery>
{
    public GetSaasCategoriesQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(200)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Q"));
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
