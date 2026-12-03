using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategoryDetails;

public class GetCompanyExpenseCategoryDetailsQueryValidator : AbstractValidator<GetCompanyExpenseCategoryDetailsQuery>
{
    public GetCompanyExpenseCategoryDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
