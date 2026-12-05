using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategories;

public class GetCompanyExpenseCategoriesQueryValidator : AbstractValidator<GetCompanyExpenseCategoriesQuery>
{
    public GetCompanyExpenseCategoriesQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(200)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Q"));
    }
}
